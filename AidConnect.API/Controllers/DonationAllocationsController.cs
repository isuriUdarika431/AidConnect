using AidConnect.API.Security;

using AidConnect.API.Data;
using AidConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AidConnect.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = AppRoles.DonorManagers)]
    public class DonationAllocationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DonationAllocationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<DonationAllocation>>> GetAllocations()
        {
            return await _context.DonationAllocations
                .AsNoTracking()
                .OrderByDescending(a => a.AllocatedAt)
                .ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<DonationAllocation>> GetAllocation(int id)
        {
            var allocation = await _context.DonationAllocations
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (allocation == null)
                return NotFound("Donation allocation not found.");

            return Ok(allocation);
        }

        [HttpGet("donation/{donationId}")]
        public async Task<ActionResult<IEnumerable<DonationAllocation>>> GetByDonation(int donationId)
        {
            var donationExists = await _context.Donations
                .AnyAsync(d => d.Id == donationId);

            if (!donationExists)
                return NotFound("Donation not found.");

            return await _context.DonationAllocations
                .AsNoTracking()
                .Where(a => a.DonationId == donationId)
                .OrderByDescending(a => a.AllocatedAt)
                .ToListAsync();
        }

        [HttpGet("disaster/{disasterId}")]
        public async Task<ActionResult<IEnumerable<DonationAllocation>>> GetByDisaster(int disasterId)
        {
            var disasterExists = await _context.Disasters
                .AnyAsync(d => d.Id == disasterId);

            if (!disasterExists)
                return NotFound("Disaster not found.");

            return await _context.DonationAllocations
                .AsNoTracking()
                .Where(a => a.DisasterId == disasterId)
                .OrderByDescending(a => a.AllocatedAt)
                .ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<DonationAllocation>> CreateAllocation(
            DonationAllocation allocation)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var donation = await _context.Donations
                .FirstOrDefaultAsync(d => d.Id == allocation.DonationId);

            if (donation == null)
                return BadRequest("Invalid donation ID.");

            var disasterExists = await _context.Disasters
                .AnyAsync(d => d.Id == allocation.DisasterId);

            if (!disasterExists)
                return BadRequest("Invalid disaster ID.");

            if (donation.Status != "Received" &&
                donation.Status != "Allocated")
                return BadRequest("Only received donations can be allocated.");

            if (string.IsNullOrWhiteSpace(allocation.AllocatedTo))
                return BadRequest("Allocated To is required.");

            if (string.IsNullOrWhiteSpace(allocation.Purpose))
                return BadRequest("Allocation purpose is required.");

            var existingAllocations = _context.DonationAllocations
                .Where(a => a.DonationId == donation.Id &&
                            a.Status != "Cancelled");

            if (string.Equals(donation.DonationType, "Cash",
                StringComparison.OrdinalIgnoreCase))
            {
                if (!allocation.AmountAllocated.HasValue ||
                    allocation.AmountAllocated.Value <= 0)
                    return BadRequest("A valid allocated amount is required.");

                if (allocation.QuantityAllocated.HasValue)
                    return BadRequest("Cash donations cannot have an allocated quantity.");

                var alreadyAllocated = await existingAllocations
                    .SumAsync(a => a.AmountAllocated ?? 0);

                if (alreadyAllocated + allocation.AmountAllocated.Value >
                    donation.Amount.GetValueOrDefault())
                    return BadRequest("Allocation exceeds the available donation amount.");

                allocation.QuantityAllocated = null;
                allocation.Unit = "";
            }
            else if (string.Equals(donation.DonationType, "Material",
                StringComparison.OrdinalIgnoreCase))
            {
                if (!allocation.QuantityAllocated.HasValue ||
                    allocation.QuantityAllocated.Value <= 0)
                    return BadRequest("A valid allocated quantity is required.");

                if (allocation.AmountAllocated.HasValue)
                    return BadRequest("Material donations cannot have an allocated amount.");

                if (!string.Equals(
                    allocation.Unit?.Trim(),
                    donation.Unit?.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                    return BadRequest("Allocation unit must match the donation unit.");

                var alreadyAllocated = await existingAllocations
                    .SumAsync(a => a.QuantityAllocated ?? 0);

                if (alreadyAllocated + allocation.QuantityAllocated.Value >
                    donation.Quantity.GetValueOrDefault())
                    return BadRequest("Allocation exceeds the available donation quantity.");

                allocation.AmountAllocated = null;
                allocation.Unit = donation.Unit ?? "";
            }
            else
            {
                return BadRequest("Unsupported donation type.");
            }

            allocation.Id = 0;
            allocation.AllocatedTo = allocation.AllocatedTo.Trim();
            allocation.Purpose = allocation.Purpose.Trim();
            allocation.Notes = allocation.Notes?.Trim() ?? "";
            allocation.Status = "Pending";
            allocation.AllocatedAt = DateTime.UtcNow;

            _context.DonationAllocations.Add(allocation);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return CreatedAtAction(
                nameof(GetAllocation),
                new { id = allocation.Id },
                allocation);
        }

        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateAllocationStatus(
            int id, [FromBody] string status)
        {
            var allocation = await _context.DonationAllocations
                .FindAsync(id);

            if (allocation == null)
                return NotFound("Donation allocation not found.");

            var allowedStatuses = new[]
            {
                "Pending",
                "Allocated",
                "Delivered",
                "Cancelled"
            };

            if (string.IsNullOrWhiteSpace(status) ||
                !allowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
                return BadRequest("Invalid allocation status.");

            if (allocation.Status == "Delivered" ||
                allocation.Status == "Cancelled")
                return BadRequest("Delivered or cancelled allocations cannot be changed.");

            var newStatus = allowedStatuses.First(
                s => s.Equals(status, StringComparison.OrdinalIgnoreCase));

            allocation.Status = newStatus;

            await _context.SaveChangesAsync();

            return Ok(allocation);
        }
    }
}
