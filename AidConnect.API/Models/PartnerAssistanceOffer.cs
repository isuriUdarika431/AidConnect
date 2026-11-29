using System.ComponentModel.DataAnnotations;

namespace AidConnect.API.Models;

public sealed class PartnerAssistanceOffer
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int SubmittedByUserId { get; set; }

    [Required, StringLength(80)]
    public string Category { get; set; } = string.Empty;

    [Range(1, 1_000_000)]
    public int Quantity { get; set; }

    [Required, StringLength(30)]
    public string Unit { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Location { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Notes { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string Status { get; set; } = "Pending Review";

    [StringLength(100)]
    public string ReviewedBy { get; set; } = string.Empty;

    [StringLength(1000)]
    public string ReviewNotes { get; set; } = string.Empty;

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }

    public Organization? Organization { get; set; }
    public User? SubmittedByUser { get; set; }
}
