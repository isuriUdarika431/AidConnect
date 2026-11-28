using AidConnect.API.Data;
using AidConnect.API.Models;
using AidConnect.API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace AidConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = AppRoles.PartnerManagers)]
public sealed class OrganizationsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    public OrganizationsController(ApplicationDbContext context) => _context = context;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<OrganizationResponse>>> GetOrganizations(CancellationToken cancellationToken)
    {
        var query = _context.Organizations.AsNoTracking();
        if (User.IsInRole(AppRoles.PartnerOrganisationOfficer))
        {
            var organizationId = await GetCurrentOrganizationIdAsync(cancellationToken);
            if (!organizationId.HasValue) return Ok(Array.Empty<OrganizationResponse>());
            query = query.Where(o => o.Id == organizationId.Value);
        }

        var records = await query.OrderBy(o => o.Name).ToListAsync(cancellationToken);
        return Ok(records.Select(ToResponse).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrganizationResponse>> GetOrganization(int id, CancellationToken cancellationToken)
    {
        var organization = await _context.Organizations.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        if (organization is null) return NotFound();
        if (User.IsInRole(AppRoles.PartnerOrganisationOfficer))
        {
            var currentId = await GetCurrentOrganizationIdAsync(cancellationToken);
            if (currentId != organization.Id) return Forbid();
        }
        return Ok(ToResponse(organization));
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.SystemAdministrators)]
    public async Task<ActionResult<OrganizationResponse>> CreateOrganization(
        OrganizationRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var name = request.Name.Trim();
        if (await _context.Organizations.AnyAsync(o => o.Name.ToLower() == name.ToLower(), cancellationToken))
            return Conflict(new { message = "An organisation with this name already exists." });

        var organization = new Organization
        {
            Name = name,
            OrganizationType = request.OrganizationType.Trim(),
            Country = request.Country.Trim(),
            ContactPerson = request.ContactPerson?.Trim() ?? string.Empty,
            Email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty,
            PhoneNumber = request.PhoneNumber?.Trim() ?? string.Empty,
            Address = request.Address?.Trim() ?? string.Empty,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Organizations.Add(organization);
        await _context.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetOrganization), new { id = organization.Id }, ToResponse(organization));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.SystemAdministrators)]
    public async Task<IActionResult> UpdateOrganization(int id, OrganizationRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var organization = await _context.Organizations.FindAsync(new object[] { id }, cancellationToken);
        if (organization is null) return NotFound();
        var name = request.Name.Trim();
        if (await _context.Organizations.AnyAsync(o => o.Id != id && o.Name.ToLower() == name.ToLower(), cancellationToken))
            return Conflict(new { message = "Another organisation already uses this name." });

        organization.Name = name;
        organization.OrganizationType = request.OrganizationType.Trim();
        organization.Country = request.Country.Trim();
        organization.ContactPerson = request.ContactPerson?.Trim() ?? string.Empty;
        organization.Email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        organization.PhoneNumber = request.PhoneNumber?.Trim() ?? string.Empty;
        organization.Address = request.Address?.Trim() ?? string.Empty;
        organization.IsActive = request.IsActive;
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.SystemAdministrators)]
    public async Task<IActionResult> DeleteOrganization(int id, CancellationToken cancellationToken)
    {
        var organization = await _context.Organizations.FindAsync(new object[] { id }, cancellationToken);
        if (organization is null) return NotFound();
        var hasUsers = await _context.Users.AnyAsync(u => u.OrganizationId == id, cancellationToken);
        var hasOffers = await _context.PartnerAssistanceOffers.AnyAsync(o => o.OrganizationId == id, cancellationToken);
        if (hasUsers || hasOffers)
            return Conflict(new { message = "This organisation is linked to user accounts or assistance offers. Deactivate it instead of deleting it." });
        _context.Organizations.Remove(organization);
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<int?> GetCurrentOrganizationIdAsync(CancellationToken cancellationToken)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdText, out var userId)) return null;
        return await _context.Users.Where(u => u.Id == userId)
            .Select(u => u.OrganizationId).FirstOrDefaultAsync(cancellationToken);
    }

    private static OrganizationResponse ToResponse(Organization organization) => new()
    {
        Id = organization.Id, Name = organization.Name, OrganizationType = organization.OrganizationType,
        Country = organization.Country, ContactPerson = organization.ContactPerson, Email = organization.Email,
        PhoneNumber = organization.PhoneNumber, Address = organization.Address,
        IsActive = organization.IsActive, CreatedAt = organization.CreatedAt
    };
}

public sealed class OrganizationRequest
{
    [Required, StringLength(160)] public string Name { get; set; } = string.Empty;
    [Required, StringLength(60)] public string OrganizationType { get; set; } = "NGO";
    [Required, StringLength(80)] public string Country { get; set; } = string.Empty;
    [StringLength(100)] public string? ContactPerson { get; set; }
    [EmailAddress, StringLength(160)] public string? Email { get; set; }
    [StringLength(30)] public string? PhoneNumber { get; set; }
    [StringLength(300)] public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class OrganizationResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string OrganizationType { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string ContactPerson { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
