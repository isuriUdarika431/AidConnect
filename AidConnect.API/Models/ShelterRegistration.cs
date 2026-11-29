namespace AidConnect.API.Models
{
    public class ShelterRegistration
    {
        public int Id { get; set; }

        public int ShelterId { get; set; }

        public int UserId { get; set; }

        public int NumberOfPeople { get; set; }

        public DateTime CheckInDate { get; set; } = DateTime.UtcNow;

        public DateTime? CheckOutDate { get; set; }

        public string Status { get; set; } = "Active";

        public string Notes { get; set; } = string.Empty;
    }
}
