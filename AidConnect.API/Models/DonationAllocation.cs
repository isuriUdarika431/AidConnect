
namespace AidConnect.API.Models
{
    public class DonationAllocation
    {
        public int Id { get; set; }

        public int DonationId { get; set; }

        public int DisasterId { get; set; }

        public decimal? AmountAllocated { get; set; }

        public decimal? QuantityAllocated { get; set; }

        public string Unit { get; set; } = string.Empty;

        public string AllocatedTo { get; set; } = string.Empty;

        public string Purpose { get; set; } = string.Empty;

        public string Status { get; set; } = "Pending";

        public DateTime AllocatedAt { get; set; } = DateTime.UtcNow;

        public string Notes { get; set; } = string.Empty;
    }
}
