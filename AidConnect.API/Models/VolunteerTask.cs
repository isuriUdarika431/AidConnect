namespace AidConnect.API.Models
{
    public class VolunteerTask
    {
        public int Id { get; set; }

        public int VolunteerId { get; set; }

        public string TaskTitle { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public DateTime AssignedDate { get; set; } = DateTime.UtcNow;

        public DateTime? DueDate { get; set; }

        public string Status { get; set; } = "Assigned";

        public string Priority { get; set; } = "Medium";

        public DateTime? AcceptedAt { get; set; }

        public DateTime? CompletedAt { get; set; }
    }
}
