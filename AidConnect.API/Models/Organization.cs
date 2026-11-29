using System.ComponentModel.DataAnnotations;

namespace AidConnect.API.Models;

public sealed class Organization
{
    public int Id { get; set; }

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string OrganizationType { get; set; } = "NGO";

    [Required, StringLength(80)]
    public string Country { get; set; } = string.Empty;

    [StringLength(100)]
    public string ContactPerson { get; set; } = string.Empty;

    [EmailAddress, StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    [StringLength(300)]
    public string Address { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<PartnerAssistanceOffer> AssistanceOffers { get; set; } = new List<PartnerAssistanceOffer>();
}
