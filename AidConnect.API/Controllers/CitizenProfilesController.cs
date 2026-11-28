using AidConnect.API.Data;
using AidConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace AidConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Citizen")]
public sealed class CitizenProfilesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    public CitizenProfilesController(ApplicationDbContext context) => _context = context;

    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await _context.CitizenProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        return profile is null ? Ok(new CitizenProfileResponse { UserId = userId }) : Ok(ToResponse(profile));
    }

    [HttpPut("me")]
    public async Task<IActionResult> SaveMyProfile(CitizenProfileRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await _context.CitizenProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null)
        {
            profile = new CitizenProfile { UserId = userId };
            _context.CitizenProfiles.Add(profile);
        }
        profile.HouseholdType = request.HouseholdType.Trim();
        profile.HouseholdSize = request.HouseholdSize;
        profile.Address = request.Address?.Trim() ?? string.Empty;
        profile.PreferredLanguage = request.PreferredLanguage.Trim();
        profile.AccessibilityNeeds = request.AccessibilityNeeds?.Trim() ?? string.Empty;
        profile.EmergencyContactName = request.EmergencyContactName?.Trim() ?? string.Empty;
        profile.EmergencyContactPhone = request.EmergencyContactPhone?.Trim() ?? string.Empty;
        profile.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(profile));
    }

    private bool TryGetUserId(out int userId) => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private static CitizenProfileResponse ToResponse(CitizenProfile profile) => new()
    {
        UserId = profile.UserId, HouseholdType = profile.HouseholdType, HouseholdSize = profile.HouseholdSize,
        Address = profile.Address, PreferredLanguage = profile.PreferredLanguage,
        AccessibilityNeeds = profile.AccessibilityNeeds, EmergencyContactName = profile.EmergencyContactName,
        EmergencyContactPhone = profile.EmergencyContactPhone, UpdatedAt = profile.UpdatedAt
    };
}

public class CitizenProfileRequest
{
    [Required, StringLength(30)] public string HouseholdType { get; set; } = "Individual";
    [Range(1, 100)] public int HouseholdSize { get; set; } = 1;
    [StringLength(300)] public string Address { get; set; } = string.Empty;
    [Required, StringLength(20)] public string PreferredLanguage { get; set; } = "English";
    [StringLength(1000)] public string AccessibilityNeeds { get; set; } = string.Empty;
    [StringLength(100)] public string EmergencyContactName { get; set; } = string.Empty;
    [StringLength(30)] public string EmergencyContactPhone { get; set; } = string.Empty;
}

public sealed class CitizenProfileResponse : CitizenProfileRequest
{
    public int UserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
