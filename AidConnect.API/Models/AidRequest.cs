
namespace AidConnect.API.Models
{
    public class AidRequest
    {
        public int Id { get; set; }

        public string RequestTitle { get; set; } = string.Empty;

        public string RequestType { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public double Latitude { get; set; }

        public double Longitude { get; set; }

        public int PeopleAffected { get; set; }

        public string Priority { get; set; } = "Medium";

        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }

        public int? DisasterId { get; set; }

        // One Aid Request can contain multiple resource items
        public ICollection<AidRequestItem> Items { get; set; }
            = new List<AidRequestItem>();
    }
}
