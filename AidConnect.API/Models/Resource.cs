namespace AidConnect.API.Models
{
    public class Resource
    {
        public int Id { get; set; }

        public string ResourceName { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public int QuantityAvailable { get; set; }

        public string Unit { get; set; } = string.Empty;

        public string StorageLocation { get; set; } = string.Empty;

        public string Status { get; set; } = "Available";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}