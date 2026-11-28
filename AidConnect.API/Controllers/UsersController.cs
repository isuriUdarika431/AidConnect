using AidConnect.API.Data;
using AidConnect.API.Models;
using AidConnect.API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace AidConnect.API.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = AppRoles.SystemAdministrators)]
public sealed class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public UsersController(ApplicationDbContext context) => _context = context;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserResponse>>> GetUsers(CancellationToken cancellationToken)
    {
        var users = await _context.Users.AsNoTracking()
            .OrderBy(u => u.Role).ThenBy(u => u.FullName)
            .Select(u => new UserResponse
            {
                Id = u.Id, FullName = u.FullName, Email = u.Email,
                PhoneNumber = u.PhoneNumber, Role = u.Role,
                OrganizationId = u.OrganizationId, OrganizationName = u.Organization != null ? u.Organization.Name : null,
                IsActive = u.IsActive, CreatedAt = u.CreatedAt
            }).ToListAsync(cancellationToken);
        return Ok(users);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserResponse>> GetUser(int id, CancellationToken cancellationToken)
    {
        var user = await _context.Users.AsNoTracking().Include(u => u.Organization).FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null) return NotFound(new { message = "User not found." });
        return Ok(ToResponse(user));
    }

    /// <summary>Creates staff accounts. Role is validated on the server; public registration cannot choose staff roles.</summary>
    [HttpPost("staff")]
    public async Task<ActionResult<UserResponse>> CreateStaffUser(CreateStaffUserRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _context.Users.AnyAsync(u => u.Email.ToLower() == email, cancellationToken))
            return Conflict(new { message = "An account with this email already exists." });

        var role = AppRoles.Staff.FirstOrDefault(r =>
            string.Equals(r, request.Role.Trim(), StringComparison.OrdinalIgnoreCase));
        if (role is null)
            return BadRequest(new { message = "Select one of the approved staff roles." });

        int? organizationId = null;
        if (role == AppRoles.PartnerOrganisationOfficer)
        {
            if (!request.OrganizationId.HasValue)
                return BadRequest(new { message = "An organisation must be selected for a Partner Organisation Officer." });
            var organisationExists = await _context.Organizations.AnyAsync(
                o => o.Id == request.OrganizationId.Value && o.IsActive, cancellationToken);
            if (!organisationExists)
                return BadRequest(new { message = "The selected organisation does not exist or is inactive." });
            organizationId = request.OrganizationId;
        }

        var user = new User
        {
            FullName = request.FullName.Trim(), Email = email,
            PhoneNumber = request.PhoneNumber.Trim(), Role = role,
            OrganizationId = organizationId,
            IsActive = true, CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, ToResponse(user));
    }

    [HttpPut("{id:int}/role")]
    public async Task<IActionResult> ChangeRole(int id, ChangeUserRoleRequest request, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null) return NotFound(new { message = "User not found." });

        var role = AppRoles.All.FirstOrDefault(r =>
            string.Equals(r, request.Role.Trim(), StringComparison.OrdinalIgnoreCase));
        if (role is null) return BadRequest(new { message = "Invalid role." });

        if (AppRoles.IsSystemAdministrator(user.Role) && !AppRoles.IsSystemAdministrator(role))
        {
            var activeAdmins = await _context.Users.CountAsync(u => u.IsActive &&
                (u.Role == "Admin" || u.Role == AppRoles.SystemAdministrator), cancellationToken);
            if (activeAdmins <= 1)
                return Conflict(new { message = "The last active system administrator cannot be demoted." });
        }

        if (role == AppRoles.PartnerOrganisationOfficer)
        {
            var organizationId = request.OrganizationId ?? user.OrganizationId;
            if (!organizationId.HasValue || !await _context.Organizations.AnyAsync(
                o => o.Id == organizationId.Value && o.IsActive, cancellationToken))
                return BadRequest(new { message = "Select an active organisation for this Partner Organisation Officer." });
            user.OrganizationId = organizationId;
        }
        else
        {
            user.OrganizationId = null;
        }

        user.Role = role;
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> ChangeStatus(int id, ChangeUserStatusRequest request, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null) return NotFound(new { message = "User not found." });

        if (!request.IsActive && AppRoles.IsSystemAdministrator(user.Role))
        {
            var activeAdmins = await _context.Users.CountAsync(u => u.IsActive &&
                (u.Role == "Admin" || u.Role == AppRoles.SystemAdministrator), cancellationToken);
            if (activeAdmins <= 1)
                return Conflict(new { message = "The last active system administrator cannot be deactivated." });
        }

        user.IsActive = request.IsActive;
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static UserResponse ToResponse(User user) => new()
    {
        Id = user.Id, FullName = user.FullName, Email = user.Email,
        PhoneNumber = user.PhoneNumber, Role = user.Role,
        OrganizationId = user.OrganizationId, OrganizationName = user.Organization?.Name,
        IsActive = user.IsActive, CreatedAt = user.CreatedAt
    };
}

public sealed class CreateStaffUserRequest
{
    [Required, StringLength(100)] public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, Phone] public string PhoneNumber { get; set; } = string.Empty;
    [Required, MinLength(10)] public string Password { get; set; } = string.Empty;
    [Required] public string Role { get; set; } = string.Empty;
    public int? OrganizationId { get; set; }
}

public sealed class ChangeUserRoleRequest
{
    [Required] public string Role { get; set; } = string.Empty;
    public int? OrganizationId { get; set; }
}

public sealed class ChangeUserStatusRequest
{
    public bool IsActive { get; set; }
}

public sealed class UserResponse
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? OrganizationId { get; set; }
    public string? OrganizationName { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
