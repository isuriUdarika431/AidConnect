
namespace AidConnect.API.Models
{
    public class AIRecommendation
    {
        public int Id { get; set; }

        public int? AidRequestId { get; set; }

        public string RecommendationType { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string RecommendedAction { get; set; } = string.Empty;

        // Confidence indicator stored between 0 and 1
        public double ConfidenceScore { get; set; }

        // Priority suggested by the AI
        public string RecommendedPriority { get; set; } = string.Empty;

        // Priority selected by the authorised officer
        public string HumanOverridePriority { get; set; } = string.Empty;

        // Final priority after human review
        public string FinalPriority { get; set; } = string.Empty;

        public string HumanDecision { get; set; } = "Pending";

        public string ReviewedBy { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ReviewedAt { get; set; }

        public string ReviewNotes { get; set; } = string.Empty;
    }
}
