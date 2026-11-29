using System.ComponentModel.DataAnnotations;

namespace AidConnect.API.Models;

public sealed class AidRequestFeedback
{
    public int Id { get; set; }
    public int AidRequestId { get; set; }
    public int UserId { get; set; }
    [Range(1, 5)] public int Rating { get; set; }
    [StringLength(1500)] public string Comments { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
}
