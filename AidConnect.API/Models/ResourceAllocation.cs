
namespace AidConnect.API.Models
{
    public class ResourceAllocation
    {
        public int Id { get; set; }

        public int ResourceId { get; set; }

        public int DisasterId { get; set; }

        public int QuantityAllocated { get; set; }

        public string Destination { get; set; } = string.Empty;

        public string Status { get; set; } = "Pending";

        public string Priority { get; set; } = "Medium";

        public DateTime AllocatedAt { get; set; } = DateTime.UtcNow;

        public string Notes { get; set; } = string.Empty;
    }
}
