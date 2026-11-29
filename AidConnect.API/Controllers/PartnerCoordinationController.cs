using AidConnect.API.Data;
using AidConnect.API.Models;
using AidConnect.API.Security;
using AidConnect.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace AidConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class PartnerCoordinationController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly NotificationQueueService _notificationQueue;

    public PartnerCoordinationController(ApplicationDbContext context, NotificationQueueService notificationQueue)
    {
        _context = context;
        _notificationQueue = notificationQueue;
    }

    [HttpGet("overview")]
    [Authorize(Roles = AppRoles.PartnerManagers)]
    public async Task<IActionResult> GetOverview(CancellationToken cancellationToken)
    {
        var currentUser = await GetCurrentUserAsync(cancellationToken);
        if (currentUser is null) return Unauthorized();
        var partnerOnly = User.IsInRole(AppRoles.PartnerOrganisationOfficer);

        var activeDisasters = await _context.Disasters.CountAsync(d => d.Status == "Active", cancellationToken);
        var unresolvedRequests = await _context.AidRequests.CountAsync(
            r => r.Status != "Completed" && r.Status != "Rejected", cancellationToken);
        var availableResources = await _context.Resources.CountAsync(
            r => r.Status == "Available" && r.QuantityAvailable > 0, cancellationToken);
        var openShelters = await _context.Shelters.CountAsync(
            s => s.Status == "Open" && s.AvailableCapacity > 0, cancellationToken);

        var organization = currentUser.OrganizationId.HasValue
            ? await _context.Organizations.AsNoTracking().FirstOrDefaultAsync(
                o => o.Id == currentUser.OrganizationId.Value, cancellationToken)
            : null;
        if (partnerOnly && organization is null)
            return BadRequest(new { message = "Your account is not linked to an organisation. Contact the System Administrator." });

        var query = _context.PartnerAssistanceOffers.AsNoTracking();
        if (partnerOnly && currentUser.OrganizationId.HasValue)
            query = query.Where(o => o.OrganizationId == currentUser.OrganizationId.Value);

        var pendingOffers = await query.CountAsync(o => o.Status == "Pending Review", cancellationToken);
        var recentOffers = await query.OrderByDescending(o => o.SubmittedAt).Take(8)
            .Select(o => new
            {
                o.Id, o.Category, o.Quantity, o.Unit, o.Location, o.Status, o.SubmittedAt,
                OrganizationName = o.Organization != null ? o.Organization.Name : "Organisation",
                o.ReviewedBy, o.ReviewNotes
            }).ToListAsync(cancellationToken);

        var disasters = await _context.Disasters.AsNoTracking()
            .Where(d => d.Status == "Active")
            .OrderByDescending(d => d.Severity).ThenByDescending(d => d.StartDate).Take(8)
            .Select(d => new { d.Id, d.Title, d.Location, d.Severity, d.Status })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            activeDisasters, unresolvedRequests, availableResources, openShelters,
            organization = organization is null ? null : new { organization.Id, organization.Name, organization.OrganizationType, organization.Country },
            pendingOffers, recentOffers, activeDisasterList = disasters
        });
    }


    [HttpGet("offers")]
    [Authorize(Roles = AppRoles.PartnerManagers)]
    public async Task<IActionResult> GetOffers(CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync(cancellationToken);

        if (user is null)
            return Unauthorized();

        var query = _context.PartnerAssistanceOffers.AsNoTracking();

        if (User.IsInRole(AppRoles.PartnerOrganisationOfficer))
        {
            if (!user.OrganizationId.HasValue)
                return BadRequest(new
                {
                    message = "Your account is not linked to an organisation."
                });

            query = query.Where(
                o => o.OrganizationId == user.OrganizationId.Value
            );
        }

        var offers = await query
            .OrderByDescending(o => o.SubmittedAt)
            .Select(o => new
            {
                o.Id,
                o.OrganizationId,
                o.SubmittedByUserId,
                o.Category,
                o.Quantity,
                o.Unit,
                o.Location,
                o.Notes,
                o.Status,
                o.ReviewedBy,
                o.ReviewNotes,
                o.SubmittedAt,
                o.ReviewedAt,

                organization = o.Organization == null
                    ? null
                    : new
                    {
                        o.Organization.Id,
                        o.Organization.Name,
                        o.Organization.OrganizationType,
                        o.Organization.Country
                    }
            })
            .ToListAsync(cancellationToken);

        return Ok(offers);
    }


    [HttpPost("assistance-offers")]
    [Authorize(Roles = AppRoles.PartnerManagers)]
    public async Task<IActionResult> SubmitAssistanceOffer(
        PartnerAssistanceOfferRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var user = await GetCurrentUserAsync(cancellationToken);
        if (user is null) return Unauthorized();

        var organizationId = User.IsInRole(AppRoles.PartnerOrganisationOfficer)
            ? user.OrganizationId
            : request.OrganizationId ?? user.OrganizationId;
        if (!organizationId.HasValue)
            return BadRequest(new { message = "Select or assign an organisation before submitting an assistance offer." });

        var organization = await _context.Organizations.FirstOrDefaultAsync(
            o => o.Id == organizationId.Value && o.IsActive, cancellationToken);
        if (organization is null)
            return BadRequest(new { message = "The selected organisation does not exist or is inactive." });

        var offer = new PartnerAssistanceOffer
        {
            OrganizationId = organization.Id,
            SubmittedByUserId = user.Id,
            Category = request.Category.Trim(),
            Quantity = request.Quantity,
            Unit = request.Unit.Trim(),
            Location = request.Location.Trim(),
            Notes = request.Notes?.Trim() ?? string.Empty,
            Status = "Pending Review",
            SubmittedAt = DateTime.UtcNow
        };
        _context.PartnerAssistanceOffers.Add(offer);
        await _context.SaveChangesAsync(cancellationToken);

        var recipientIds = await _context.Users.AsNoTracking()
            .Where(u => u.IsActive && (u.Role == AppRoles.EmergencyCoordinator ||
                u.Role == AppRoles.IncidentCaseManager || u.Role == AppRoles.SystemAdministrator || u.Role == "Admin"))
            .Select(u => u.Id).ToListAsync(cancellationToken);

        var title = $"Partner assistance offer: {offer.Category}";
        var message = $"{organization.Name} offered {offer.Quantity} {offer.Unit} of {offer.Category} at {offer.Location}. Offer #{offer.Id} requires human review.";
        foreach (var recipientId in recipientIds.Distinct())
        {
            await _notificationQueue.QueueNotificationAsync(new NotificationQueueItem
            {
                UserId = recipientId, Title = title, Message = message,
                NotificationType = "Partner Assistance Offer"
            }, cancellationToken);
        }

        return CreatedAtAction(nameof(GetOffers), new { id = offer.Id }, new
        {
            offer.Id, offer.Status, offer.SubmittedAt,
            message = "Assistance offer saved and sent to the coordination team for review."
        });
    }

    [HttpPut("offers/{id:int}/review")]
    [Authorize(Roles = AppRoles.CrisisManagers)]
    public async Task<IActionResult> ReviewOffer(int id, PartnerOfferReviewRequest request, CancellationToken cancellationToken)
    {
        var offer = await _context.PartnerAssistanceOffers.FindAsync(new object[] { id }, cancellationToken);
        if (offer is null) return NotFound(new { message = "Assistance offer not found." });
        if (!string.Equals(offer.Status, "Pending Review", StringComparison.OrdinalIgnoreCase))
            return Conflict(new { message = "Only pending offers can be reviewed." });

        var decision = request.Decision.Trim();
        if (!new[] { "Approved", "Rejected" }.Contains(decision, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "Decision must be Approved or Rejected." });
        if (decision.Equals("Rejected", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(request.Notes))
            return BadRequest(new { message = "A reason is required when rejecting an offer." });

        offer.Status = decision.Equals("Approved", StringComparison.OrdinalIgnoreCase) ? "Approved" : "Rejected";
        offer.ReviewedBy = User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.Email) ?? "Authorised officer";
        offer.ReviewedAt = DateTime.UtcNow;
        offer.ReviewNotes = request.Notes?.Trim() ?? string.Empty;
        await _context.SaveChangesAsync(cancellationToken);
        return Ok(offer);
    }

    private async Task<User?> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        var idText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idText, out var id)) return null;
        return await _context.Users.FirstOrDefaultAsync(u => u.Id == id && u.IsActive, cancellationToken);
    }
}

public sealed class PartnerAssistanceOfferRequest
{
    public int? OrganizationId { get; set; }
    [Required, StringLength(80)] public string Category { get; set; } = string.Empty;
    [Range(1, 1_000_000)] public int Quantity { get; set; }
    [Required, StringLength(30)] public string Unit { get; set; } = string.Empty;
    [Required, StringLength(160)] public string Location { get; set; } = string.Empty;
    [StringLength(1000)] public string Notes { get; set; } = string.Empty;
}

public sealed class PartnerOfferReviewRequest
{
    [Required] public string Decision { get; set; } = string.Empty;
    [StringLength(1000)] public string Notes { get; set; } = string.Empty;
}
