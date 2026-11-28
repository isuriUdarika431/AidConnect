
using System.Text.Json.Serialization;

namespace AidConnect.API.Models
{
    public class AidRequestItem
    {
        public int Id { get; set; }

        public int AidRequestId { get; set; }

        public int ResourceId { get; set; }

        public int QuantityRequired { get; set; }

        public string Notes { get; set; } = string.Empty;

        // Navigation Properties
        [JsonIgnore]
        public AidRequest? AidRequest { get; set; }

        public Resource? Resource { get; set; }
    }
}
