
namespace AidConnect.API.Models
{
    public class Donor
    {
        public int Id { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string PhoneNumber { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public string DonorType { get; set; } = "Individual";

        public string Status { get; set; } = "Active";

        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
    }
}
