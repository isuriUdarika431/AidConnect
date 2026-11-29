
namespace AidConnect.API.Models
{
    public class Shelter
    {
        public int Id { get; set; }

        public string ShelterName { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public double Latitude { get; set; }

        public double Longitude { get; set; }

        public int TotalCapacity { get; set; }

        public int AvailableCapacity { get; set; }

        public string ContactNumber { get; set; } = string.Empty;

        public string Status { get; set; } = "Open";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
