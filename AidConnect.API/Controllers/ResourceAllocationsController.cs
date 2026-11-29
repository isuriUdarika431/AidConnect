using AidConnect.API.Security;

using AidConnect.API.Data;
using AidConnect.API.Models;
using AidConnect.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AidConnect.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ResourceAllocationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ResourceAllocationService _resourceAllocationService;

        public ResourceAllocationsController(
            ApplicationDbContext context,
            ResourceAllocationService resourceAllocationService)
        {
            _context = context;
            _resourceAllocationService = resourceAllocationService;
        }

        // GET: api/ResourceAllocations
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ResourceAllocation>>> GetAllocations()
        {
            return await _context.ResourceAllocations
                .OrderByDescending(a => a.AllocatedAt)
                .ToListAsync();
        }

        // GET: api/ResourceAllocations/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ResourceAllocation>> GetAllocation(int id)
        {
            var allocation = await _context.ResourceAllocations
                .FindAsync(id);

            if (allocation == null)
                return NotFound("Resource allocation not found.");

            return allocation;
        }

        // GET: api/ResourceAllocations/disaster/1
        [HttpGet("disaster/{disasterId}")]
        public async Task<ActionResult<IEnumerable<ResourceAllocation>>> GetDisasterAllocations(
            int disasterId)
        {
            var disaster = await _context.Disasters
                .FindAsync(disasterId);

            if (disaster == null)
                return NotFound("Disaster not found.");

            return await _context.ResourceAllocations
                .Where(a => a.DisasterId == disasterId)
                .OrderByDescending(a => a.AllocatedAt)
                .ToListAsync();
        }

        // GET: api/ResourceAllocations/by-priority
        [HttpGet("by-priority")]
        [Authorize(Roles = AppRoles.ResourceManagers)]
        public async Task<ActionResult<IEnumerable<ResourceAllocation>>> GetAllocationsByPriority()
        {
            return await _context.ResourceAllocations
                .Where(a => a.Status != "Cancelled")
                .OrderByDescending(a =>
                    a.Priority == "Critical" ? 4 :
                    a.Priority == "High" ? 3 :
                    a.Priority == "Medium" ? 2 : 1)
                .ThenBy(a => a.AllocatedAt)
                .ToListAsync();
        }

        // GET: api/ResourceAllocations/check-availability/1?quantity=100
        [HttpGet("check-availability/{resourceId}")]
        [Authorize(Roles = AppRoles.ResourceManagers)]
        public async Task<IActionResult> CheckResourceAvailability(
            int resourceId,
            [FromQuery] int quantity)
        {
            try
            {
                var result = await _resourceAllocationService
                    .CheckResourceAvailabilityAsync(
                        resourceId,
                        quantity);

                return Ok(result);
            }
            catch (KeyNotFoundException)
            {
                return NotFound("Resource not found.");
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // GET: api/ResourceAllocations/shortage-report
        // Demand vs Available Stock Report
        [HttpGet("shortage-report")]
        [Authorize(Roles = AppRoles.ResourceManagers)]
        public async Task<IActionResult> GetShortageReport()
        {
            var resources = await _context.Resources
                .AsNoTracking()
                .ToListAsync();

            var report = new List<object>();

            foreach (var resource in resources)
            {
                // Get demand from active aid requests
                var totalRequested = await _context.AidRequestItems
                    .Where(i =>
                        i.ResourceId == resource.Id &&
                        i.AidRequest != null &&
                        i.AidRequest.Status != "Rejected" &&
                        i.AidRequest.Status != "Completed")
                    .SumAsync(i => (int?)i.QuantityRequired) ?? 0;

                // Get all allocations that have not been cancelled
                var allocations = await _context.ResourceAllocations
                    .Where(a =>
                        a.ResourceId == resource.Id &&
                        a.Status != "Cancelled")
                    .ToListAsync();

                var totalAllocated = allocations
                    .Sum(a => a.QuantityAllocated);

                // Allocated, dispatched and delivered quantities
                // are treated as already handled demand.
                var remainingDemand = Math.Max(
                    totalRequested - totalAllocated,
                    0);

                // Compare remaining demand with available stock
                var shortageQuantity = Math.Max(
                    remainingDemand - resource.QuantityAvailable,
                    0);

                var stockStatus = shortageQuantity > 0
                    ? "Shortage"
                    : remainingDemand == 0
                        ? "No Pending Demand"
                        : "Sufficient Stock";

                report.Add(new
                {
                    resourceId = resource.Id,
                    resourceName = resource.ResourceName,
                    category = resource.Category,
                    unit = resource.Unit,

                    totalRequestedQuantity = totalRequested,
                    totalAllocatedQuantity = totalAllocated,

                    remainingDemand = remainingDemand,
                    availableStock = resource.QuantityAvailable,

                    shortageQuantity = shortageQuantity,
                    stockStatus = stockStatus
                });
            }

            var shortageCount = report.Count(item =>
                item.GetType()
                    .GetProperty("stockStatus")?
                    .GetValue(item)?
                    .ToString() == "Shortage");

            return Ok(new
            {
                totalResources = report.Count,
                resourcesWithShortage = shortageCount,
                resources = report
            });
        }

        // GET: api/ResourceAllocations/summary
        [HttpGet("summary")]
        [Authorize(Roles = AppRoles.ResourceManagers)]
        public async Task<IActionResult> GetAllocationSummary()
        {
            var allocations = await _context.ResourceAllocations
                .AsNoTracking()
                .ToListAsync();

            var summary = new
            {
                TotalAllocations = allocations.Count,

                TotalQuantityAllocated = allocations
                    .Where(a => a.Status != "Cancelled")
                    .Sum(a => a.QuantityAllocated),

                ActiveAllocations = allocations.Count(a =>
                    a.Status == "Allocated" ||
                    a.Status == "Dispatched"),

                DeliveredAllocations = allocations.Count(a =>
                    a.Status == "Delivered"),

                CancelledAllocations = allocations.Count(a =>
                    a.Status == "Cancelled"),

                CriticalPriorityAllocations = allocations.Count(a =>
                    a.Priority == "Critical"),

                HighPriorityAllocations = allocations.Count(a =>
                    a.Priority == "High"),

                MediumPriorityAllocations = allocations.Count(a =>
                    a.Priority == "Medium"),

                LowPriorityAllocations = allocations.Count(a =>
                    a.Priority == "Low")
            };

            return Ok(summary);
        }

        // GET: api/ResourceAllocations/check-eligibility
        // Example:
        // ?resourceId=1&disasterId=1&quantity=100&priority=Medium
        [HttpGet("check-eligibility")]
        [Authorize(Roles = AppRoles.ResourceManagers)]
        public async Task<IActionResult> CheckAllocationEligibility(
            [FromQuery] int resourceId,
            [FromQuery] int disasterId,
            [FromQuery] int quantity,
            [FromQuery] string priority)
        {
            try
            {
                var result = await _resourceAllocationService
                    .CheckAllocationRequirementsAsync(
                        resourceId,
                        disasterId,
                        quantity,
                        priority);

                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // POST: api/ResourceAllocations
        [HttpPost]
        [Authorize(Roles = AppRoles.ResourceManagers)]
        public async Task<ActionResult<ResourceAllocation>> CreateAllocation(
            ResourceAllocation allocation)
        {
            if (allocation == null)
                return BadRequest("Allocation details are required.");

            if (allocation.QuantityAllocated <= 0)
                return BadRequest(
                    "Allocated quantity must be greater than zero.");

            if (string.IsNullOrWhiteSpace(allocation.Destination))
                return BadRequest("Destination is required.");

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var resource = await _context.Resources
                .FirstOrDefaultAsync(
                    r => r.Id == allocation.ResourceId);

            if (resource == null)
                return BadRequest("Invalid resource ID.");

            var disaster = await _context.Disasters
                .FirstOrDefaultAsync(
                    d => d.Id == allocation.DisasterId);

            if (disaster == null)
                return BadRequest("Invalid disaster ID.");

            AllocationEligibilityResult eligibility;

            try
            {
                eligibility = await _resourceAllocationService
                    .CheckAllocationRequirementsAsync(
                        allocation.ResourceId,
                        allocation.DisasterId,
                        allocation.QuantityAllocated,
                        allocation.Priority);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }

            if (!eligibility.CanAllocate)
            {
                return BadRequest(new
                {
                    message = eligibility.Message,
                    disasterSeverity = eligibility.DisasterSeverity,
                    requestedPriority = eligibility.RequestedPriority,
                    effectivePriority = eligibility.EffectivePriority,
                    availableQuantity = eligibility.AvailableQuantity,
                    requestedQuantity = eligibility.RequestedQuantity,
                    shortageQuantity = eligibility.ShortageQuantity,
                    disasterStatus = eligibility.DisasterStatus
                });
            }

            // Deduct available resource quantity
            resource.QuantityAvailable -=
                allocation.QuantityAllocated;

            // Save effective priority determined by disaster severity
            allocation.Id = 0;
            allocation.Priority = eligibility.EffectivePriority;
            allocation.AllocatedAt = DateTime.UtcNow;
            allocation.Status = "Allocated";

            _context.ResourceAllocations.Add(allocation);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return CreatedAtAction(
                nameof(GetAllocation),
                new { id = allocation.Id },
                allocation);
        }

        // PUT: api/ResourceAllocations/5/status
        [HttpPut("{id}/status")]
        [Authorize(Roles = AppRoles.ResourceManagers)]
        public async Task<IActionResult> UpdateAllocationStatus(
            int id,
            [FromBody] string status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return BadRequest(
                    "Allocation status is required.");

            var allocation = await _context.ResourceAllocations
                .FirstOrDefaultAsync(a => a.Id == id);

            if (allocation == null)
                return NotFound(
                    "Resource allocation not found.");

            var newStatus = status.Trim();

            var allowedStatuses = new[]
            {
                "Allocated",
                "Dispatched",
                "Delivered",
                "Cancelled"
            };

            var matchedStatus = allowedStatuses.FirstOrDefault(
                s => s.Equals(
                    newStatus,
                    StringComparison.OrdinalIgnoreCase));

            if (matchedStatus == null)
                return BadRequest(
                    "Invalid allocation status.");

            if (allocation.Status == "Cancelled")
                return BadRequest(
                    "A cancelled allocation cannot be updated.");

            if (allocation.Status == "Delivered")
                return BadRequest(
                    "A delivered allocation cannot be updated.");

            if (matchedStatus == "Cancelled" &&
                allocation.Status != "Allocated")
            {
                return BadRequest(
                    "Only allocated resources can be cancelled.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            if (matchedStatus == "Cancelled")
            {
                var resource = await _context.Resources
                    .FirstOrDefaultAsync(
                        r => r.Id == allocation.ResourceId);

                if (resource == null)
                    return BadRequest(
                        "Related resource not found.");

                // Restore resource quantity after cancellation
                resource.QuantityAvailable +=
                    allocation.QuantityAllocated;
            }

            allocation.Status = matchedStatus;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(allocation);
        }
    }
}
