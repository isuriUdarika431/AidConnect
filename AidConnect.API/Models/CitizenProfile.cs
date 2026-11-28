using System.ComponentModel.DataAnnotations;

namespace AidConnect.API.Models;

public sealed class CitizenProfile
{
    public int Id { get; set; }
    public int UserId { get; set; }
    [Required, StringLength(30)] public string HouseholdType { get; set; } = "Individual";
    [Range(1, 100)] public int HouseholdSize { get; set; } = 1;
    [StringLength(300)] public string Address { get; set; } = string.Empty;
    [StringLength(20)] public string PreferredLanguage { get; set; } = "English";
    [StringLength(1000)] public string AccessibilityNeeds { get; set; } = string.Empty;
    [StringLength(100)] public string EmergencyContactName { get; set; } = string.Empty;
    [StringLength(30)] public string EmergencyContactPhone { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
