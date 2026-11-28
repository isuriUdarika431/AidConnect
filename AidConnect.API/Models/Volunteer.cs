
namespace AidConnect.API.Models
{
    public class Volunteer
    {
        public int Id { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string PhoneNumber { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public string Skills { get; set; } = string.Empty;

        public string Availability { get; set; } = "Available";

        public string Status { get; set; } = "Active";

        public string VerificationStatus { get; set; } = "Pending";

        public string VerifiedBy { get; set; } = string.Empty;

        public DateTime? VerifiedAt { get; set; }

        public string VerificationNotes { get; set; } = string.Empty;

        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
    }
}
