
namespace AidConnect.API.Models
{
    public class Disaster
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string DisasterType { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public double Latitude { get; set; }

        public double Longitude { get; set; }

        public string Severity { get; set; } = "Medium";

        public string Status { get; set; } = "Active";

        public DateTime StartDate { get; set; } = DateTime.UtcNow;

        public int CreatedByUserId { get; set; }
    }
}
