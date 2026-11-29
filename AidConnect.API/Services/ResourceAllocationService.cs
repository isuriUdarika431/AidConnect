
using AidConnect.API.Data;
using AidConnect.API.Strategies;
using Microsoft.EntityFrameworkCore;

namespace AidConnect.API.Services
{
    public class ResourceAllocationService
    {
        private readonly ApplicationDbContext _context;
        private readonly IAllocationStrategyFactory _strategyFactory;

        public ResourceAllocationService(
            ApplicationDbContext context,
            IAllocationStrategyFactory strategyFactory)
        {
            _context = context;
            _strategyFactory = strategyFactory;
        }

        // Check resource stock availability
        public async Task<ResourceAllocationResult> CheckResourceAvailabilityAsync(
            int resourceId,
            int requestedQuantity)
        {
            if (resourceId <= 0)
                throw new ArgumentException("Invalid resource ID.");

            if (requestedQuantity <= 0)
                throw new ArgumentException(
                    "Requested quantity must be greater than zero.");

            var resource = await _context.Resources
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == resourceId);

            if (resource == null)
                throw new KeyNotFoundException("Resource not found.");

            int availableQuantity = resource.QuantityAvailable;

            bool resourceIsAvailable =
                resource.Status.Equals(
                    "Available",
                    StringComparison.OrdinalIgnoreCase);

            bool isAvailable =
                resourceIsAvailable &&
                availableQuantity >= requestedQuantity;

            int shortage = Math.Max(
                requestedQuantity - availableQuantity,
                0);

            return new ResourceAllocationResult
            {
                ResourceId = resource.Id,
                ResourceName = resource.ResourceName,
                ResourceStatus = resource.Status,
                RequestedQuantity = requestedQuantity,
                AvailableQuantity = availableQuantity,
                IsAvailable = isAvailable,
                ShortageQuantity = shortage,

                Message = !resourceIsAvailable
                    ? "Resource is not currently available for allocation."
                    : shortage > 0
                        ? $"Resource shortage detected. Additional {shortage} units are required."
                        : "Sufficient stock is available."
            };
        }

        // Strategy Pattern: effective priority is calculated by a pluggable strategy.
        private string DetermineEffectivePriority(
            string requestedPriority,
            string disasterSeverity)
        {
            return _strategyFactory
                .Create("highest-priority-wins")
                .Calculate(requestedPriority, disasterSeverity);
        }

        // Standardize priority values
        private string GetStandardPriority(string priority)
        {
            return priority.Trim().ToLowerInvariant() switch
            {
                "low" => "Low",
                "medium" => "Medium",
                "high" => "High",
                "critical" => "Critical",
                _ => priority
            };
        }

        // Check all requirements before resource allocation
        public async Task<AllocationEligibilityResult> CheckAllocationRequirementsAsync(
            int resourceId,
            int disasterId,
            int requestedQuantity,
            string priority)
        {
            if (resourceId <= 0)
                throw new ArgumentException("Invalid resource ID.");

            if (disasterId <= 0)
                throw new ArgumentException("Invalid disaster ID.");

            if (requestedQuantity <= 0)
                throw new ArgumentException(
                    "Requested quantity must be greater than zero.");

            // Get resource
            var resource = await _context.Resources
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == resourceId);

            if (resource == null)
                throw new KeyNotFoundException("Resource not found.");

            // Get disaster
            var disaster = await _context.Disasters
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == disasterId);

            if (disaster == null)
                throw new KeyNotFoundException("Disaster not found.");

            // 1. Determine effective priority
            string effectivePriority = DetermineEffectivePriority(
                priority,
                disaster.Severity);

            // 2. Check resource status
            bool resourceIsAvailable =
                !string.IsNullOrWhiteSpace(resource.Status) &&
                resource.Status.Equals(
                    "Available",
                    StringComparison.OrdinalIgnoreCase);

            // 3. Check available stock
            int availableQuantity = resource.QuantityAvailable;

            bool sufficientStock =
                availableQuantity >= requestedQuantity;

            int stockShortage = Math.Max(
                requestedQuantity - availableQuantity,
                0);

            // 4. Check disaster status
            bool disasterIsActive =
                !string.IsNullOrWhiteSpace(disaster.Status) &&
                disaster.Status.Equals(
                    "Active",
                    StringComparison.OrdinalIgnoreCase);

            // 5. Calculate pending demand for this resource
            // and this specific disaster
            int totalRequestedDemand =
                await _context.AidRequestItems
                    .Where(item =>
                        item.ResourceId == resourceId &&
                        item.AidRequest != null &&
                        item.AidRequest.DisasterId == disasterId &&
                        item.AidRequest.Status != "Rejected" &&
                        item.AidRequest.Status != "Completed")
                    .SumAsync(item =>
                        (int?)item.QuantityRequired) ?? 0;

            // 6. Calculate previous allocations for this
            // resource and disaster
            int totalAlreadyAllocated =
                await _context.ResourceAllocations
                    .Where(a =>
                        a.ResourceId == resourceId &&
                        a.DisasterId == disasterId &&
                        a.Status != "Cancelled")
                    .SumAsync(a =>
                        (int?)a.QuantityAllocated) ?? 0;

            // 7. Calculate remaining demand
            int remainingDemand = Math.Max(
                totalRequestedDemand - totalAlreadyAllocated,
                0);

            bool sufficientDemand =
                remainingDemand >= requestedQuantity;

            int demandShortage = Math.Max(
                requestedQuantity - remainingDemand,
                0);

            // 8. Final allocation decision
            bool canAllocate =
                resourceIsAvailable &&
                sufficientStock &&
                disasterIsActive &&
                sufficientDemand;

            // 9. Prepare decision message
            string message;

            if (!disasterIsActive)
            {
                message =
                    "Allocation cannot proceed because the disaster is not active.";
            }
            else if (!resourceIsAvailable)
            {
                message =
                    "Allocation cannot proceed because the resource is not available.";
            }
            else if (!sufficientStock)
            {
                message =
                    $"Insufficient stock. Additional {stockShortage} units are required.";
            }
            else if (!sufficientDemand)
            {
                message =
                    $"Allocation exceeds remaining demand. Only {remainingDemand} units are currently required.";
            }
            else
            {
                message =
                    $"All allocation requirements satisfied. Effective priority: {effectivePriority}.";
            }

            return new AllocationEligibilityResult
            {
                ResourceId = resource.Id,
                ResourceName = resource.ResourceName,
                ResourceStatus = resource.Status,

                DisasterId = disaster.Id,
                DisasterTitle = disaster.Title,
                DisasterSeverity = disaster.Severity,
                DisasterStatus = disaster.Status,

                RequestedPriority = GetStandardPriority(priority),
                EffectivePriority = effectivePriority,

                RequestedQuantity = requestedQuantity,
                AvailableQuantity = availableQuantity,

                StockShortageQuantity = stockShortage,

                TotalRequestedDemand = totalRequestedDemand,
                TotalAlreadyAllocated = totalAlreadyAllocated,
                RemainingDemand = remainingDemand,
                DemandShortageQuantity = demandShortage,

                IsResourceAvailable = resourceIsAvailable,
                IsStockSufficient = sufficientStock,
                IsDisasterActive = disasterIsActive,
                IsDemandSufficient = sufficientDemand,

                CanAllocate = canAllocate,
                Message = message
            };
        }
    }

    public class ResourceAllocationResult
    {
        public int ResourceId { get; set; }
        public string ResourceName { get; set; } = string.Empty;
        public string ResourceStatus { get; set; } = string.Empty;

        public int RequestedQuantity { get; set; }
        public int AvailableQuantity { get; set; }

        public bool IsAvailable { get; set; }

        public int ShortageQuantity { get; set; }

        public string Message { get; set; } = string.Empty;
    }

    public class AllocationEligibilityResult
    {
        public int ResourceId { get; set; }
        public string ResourceName { get; set; } = string.Empty;
        public string ResourceStatus { get; set; } = string.Empty;

        public int DisasterId { get; set; }
        public string DisasterTitle { get; set; } = string.Empty;
        public string DisasterSeverity { get; set; } = string.Empty;
        public string DisasterStatus { get; set; } = string.Empty;

        public string RequestedPriority { get; set; } = string.Empty;
        public string EffectivePriority { get; set; } = string.Empty;

        public int RequestedQuantity { get; set; }
        public int AvailableQuantity { get; set; }

        public int StockShortageQuantity { get; set; }

        // Backward compatibility with ResourceAllocationsController
        public int ShortageQuantity => StockShortageQuantity;

        public int TotalRequestedDemand { get; set; }
        public int TotalAlreadyAllocated { get; set; }
        public int RemainingDemand { get; set; }
        public int DemandShortageQuantity { get; set; }

        public bool IsResourceAvailable { get; set; }
        public bool IsStockSufficient { get; set; }
        public bool IsDisasterActive { get; set; }
        public bool IsDemandSufficient { get; set; }

        public bool CanAllocate { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
