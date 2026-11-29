
namespace AidConnect.API.Models
{
    public class Donation
    {
        public int Id { get; set; }

        public int DonorId { get; set; }

        // Cash or Material
        public string DonationType { get; set; } = string.Empty;

        // For cash donations
        public decimal? Amount { get; set; }

        public string Currency { get; set; } = "LKR";

        // For material donations
        public decimal? Quantity { get; set; }

        public string Unit { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public string Status { get; set; } = "Pending";

        public DateTime DonationDate { get; set; } = DateTime.UtcNow;

        public string Notes { get; set; } = string.Empty;
    }
}
