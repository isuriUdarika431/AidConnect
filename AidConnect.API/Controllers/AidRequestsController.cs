using AidConnect.API.Security;

using AidConnect.API.Data;
using AidConnect.API.Models;
using AidConnect.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AidConnect.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AidRequestsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationQueueService _notificationQueue;

        public AidRequestsController(ApplicationDbContext context, NotificationQueueService notificationQueue)
        {
            _context = context;
            _notificationQueue = notificationQueue;
        }

        // GET: api/AidRequests
        [HttpGet]
        [Authorize(Roles = AppRoles.AidRequestReaders)]
        public async Task<ActionResult<IEnumerable<AidRequest>>> GetAidRequests()
        {
            return await _context.AidRequests
                .Include(r => r.Items)
                    .ThenInclude(i => i.Resource)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        // GET: api/AidRequests/5
        [HttpGet("{id}")]
        public async Task<ActionResult<AidRequest>> GetAidRequest(int id)
        {
            var request = await _context.AidRequests
                .Include(r => r.Items)
                    .ThenInclude(i => i.Resource)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null)
                return NotFound("Aid request not found.");

            if (!CanAccessRequest(request.UserId))
                return Forbid();

            return request;
        }

        // GET: api/AidRequests/user/1
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<AidRequest>>> GetUserRequests(int userId)
        {
            if (!CanAccessRequest(userId))
                return Forbid();

            var user = await _context.Users.FindAsync(userId);

            if (user == null)
                return NotFound("User not found.");

            return await _context.AidRequests
                .Include(r => r.Items)
                    .ThenInclude(i => i.Resource)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        // POST: api/AidRequests
        [HttpPost]
        [Authorize(Roles = "Citizen")]
        public async Task<ActionResult<AidRequest>> CreateAidRequest(
            [FromBody] CreateAidRequestDto request)
        {
            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Unauthorized();

            var user = await _context.Users.FindAsync(currentUserId.Value);

            if (user == null)
                return BadRequest("Invalid user.");

            if (string.IsNullOrWhiteSpace(request.RequestTitle))
                return BadRequest("Request title is required.");

            if (string.IsNullOrWhiteSpace(request.RequestType))
                return BadRequest("Request type is required.");

            if (string.IsNullOrWhiteSpace(request.Location))
                return BadRequest("Location is required.");

            if (request.PeopleAffected <= 0)
                return BadRequest("People affected must be greater than zero.");

            if (request.DisasterId.HasValue)
            {
                var disaster = await _context.Disasters
                    .FindAsync(request.DisasterId.Value);

                if (disaster == null)
                    return BadRequest("Invalid disaster ID.");
            }

            if (request.Items == null || !request.Items.Any())
                return BadRequest("At least one resource item is required.");

            if (request.Items.Any(i =>
                i.ResourceId <= 0 || i.QuantityRequired <= 0))
            {
                return BadRequest(
                    "Each resource must have a valid ID and quantity greater than zero.");
            }

            // Prevent duplicate resource entries in the same request
            if (request.Items
                .GroupBy(i => i.ResourceId)
                .Any(g => g.Count() > 1))
            {
                return BadRequest(
                    "The same resource cannot be added more than once. Combine its quantity.");
            }

            // Duplicate aid request detection
            var normalizedType = request.RequestType.Trim().ToLower();
            var normalizedLocation = request.Location.Trim().ToLower();

            var possibleDuplicate = await _context.AidRequests.AnyAsync(r =>
                r.UserId == currentUserId.Value &&
                r.DisasterId == request.DisasterId &&
                r.RequestType.ToLower() == normalizedType &&
                r.Location.ToLower() == normalizedLocation &&
                r.Status != "Rejected");

            if (possibleDuplicate)
            {
                return Conflict(new
                {
                    message = "A similar aid request already exists.",
                    warning = "Please check your previous requests before submitting again.",
                    isDuplicate = true
                });
            }

            // Validate that all requested resources exist
            var requestedResourceIds = request.Items
                .Select(i => i.ResourceId)
                .Distinct()
                .ToList();

            var existingResourceIds = await _context.Resources
                .Where(r => requestedResourceIds.Contains(r.Id))
                .Select(r => r.Id)
                .ToListAsync();

            var invalidResourceIds = requestedResourceIds
                .Except(existingResourceIds)
                .ToList();

            if (invalidResourceIds.Any())
            {
                return BadRequest(new
                {
                    message = "One or more resource IDs are invalid.",
                    invalidResourceIds
                });
            }

            // Save request and items in one transaction
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var aidRequest = new AidRequest
                {
                    RequestTitle = request.RequestTitle.Trim(),
                    RequestType = request.RequestType.Trim(),
                    Description = request.Description ?? string.Empty,
                    Location = request.Location.Trim(),
                    Latitude = request.Latitude,
                    Longitude = request.Longitude,
                    PeopleAffected = request.PeopleAffected,
                    Priority = "Medium",
                    Status = "Pending",
                    CreatedAt = DateTime.UtcNow,
                    UserId = currentUserId.Value,
                    DisasterId = request.DisasterId
                };

                foreach (var item in request.Items)
                {
                    aidRequest.Items.Add(new AidRequestItem
                    {
                        ResourceId = item.ResourceId,
                        QuantityRequired = item.QuantityRequired,
                        Notes = item.Notes ?? string.Empty
                    });
                }

                _context.AidRequests.Add(aidRequest);

                await _context.SaveChangesAsync();
                _context.AidRequestHistories.Add(new AidRequestHistory
                {
                    AidRequestId = aidRequest.Id,
                    ChangedByUserId = currentUserId.Value,
                    ChangedByName = user.FullName,
                    EventType = "Created",
                    PreviousStatus = string.Empty,
                    NewStatus = aidRequest.Status,
                    Notes = "Assistance request submitted by citizen."
                });
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return CreatedAtAction(
                    nameof(GetAidRequest),
                    new { id = aidRequest.Id },
                    aidRequest);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // PUT: api/AidRequests/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> UpdateAidRequest(
            int id,
            [FromBody] UpdateAidRequestDto request)
        {
            var existingRequest = await _context.AidRequests
                .Include(r => r.Items)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (existingRequest == null)
                return NotFound("Aid request not found.");

            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Unauthorized();

            if (existingRequest.UserId != currentUserId.Value)
                return Forbid();

            if (existingRequest.Status != "Pending")
                return BadRequest(
                    "Only pending aid requests can be updated.");

            if (string.IsNullOrWhiteSpace(request.RequestTitle))
                return BadRequest("Request title is required.");

            if (string.IsNullOrWhiteSpace(request.RequestType))
                return BadRequest("Request type is required.");

            if (string.IsNullOrWhiteSpace(request.Location))
                return BadRequest("Location is required.");

            if (request.PeopleAffected <= 0)
                return BadRequest("People affected must be greater than zero.");

            if (request.Items == null || !request.Items.Any())
                return BadRequest("At least one resource item is required.");

            if (request.Items.Any(i =>
                i.ResourceId <= 0 || i.QuantityRequired <= 0))
            {
                return BadRequest(
                    "Each resource must have a valid ID and quantity greater than zero.");
            }

            if (request.Items
                .GroupBy(i => i.ResourceId)
                .Any(g => g.Count() > 1))
            {
                return BadRequest(
                    "The same resource cannot be added more than once.");
            }

            if (request.DisasterId.HasValue)
            {
                var disaster = await _context.Disasters
                    .FindAsync(request.DisasterId.Value);

                if (disaster == null)
                    return BadRequest("Invalid disaster ID.");
            }

            var requestedResourceIds = request.Items
                .Select(i => i.ResourceId)
                .Distinct()
                .ToList();

            var existingResourceIds = await _context.Resources
                .Where(r => requestedResourceIds.Contains(r.Id))
                .Select(r => r.Id)
                .ToListAsync();

            if (requestedResourceIds.Except(existingResourceIds).Any())
                return BadRequest("One or more resource IDs are invalid.");

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                existingRequest.RequestTitle = request.RequestTitle.Trim();
                existingRequest.RequestType = request.RequestType.Trim();
                existingRequest.Description = request.Description ?? string.Empty;
                existingRequest.Location = request.Location.Trim();
                existingRequest.Latitude = request.Latitude;
                existingRequest.Longitude = request.Longitude;
                existingRequest.PeopleAffected = request.PeopleAffected;
                existingRequest.DisasterId = request.DisasterId;

                _context.AidRequestItems.RemoveRange(existingRequest.Items);
                existingRequest.Items.Clear();

                foreach (var item in request.Items)
                {
                    existingRequest.Items.Add(new AidRequestItem
                    {
                        ResourceId = item.ResourceId,
                        QuantityRequired = item.QuantityRequired,
                        Notes = item.Notes ?? string.Empty
                    });
                }

                _context.AidRequestHistories.Add(new AidRequestHistory
                {
                    AidRequestId = existingRequest.Id,
                    ChangedByUserId = currentUserId.Value,
                    ChangedByName = User.FindFirstValue(ClaimTypes.Name) ?? "Citizen",
                    EventType = "Updated",
                    PreviousStatus = existingRequest.Status,
                    NewStatus = existingRequest.Status,
                    Notes = "Citizen updated request details."
                });
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return NoContent();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // PUT: api/AidRequests/5/status
        [HttpPut("{id}/status")]
        [Authorize(Roles = AppRoles.AidRequestManagers)]
        public async Task<IActionResult> UpdateRequestStatus(
            int id,
            [FromBody] string status)
        {
            var request = await _context.AidRequests.FindAsync(id);

            if (request == null)
                return NotFound("Aid request not found.");

            var allowedStatuses = new[]
            {
                "Pending",
                "Under Review",
                "Approved",
                "In Progress",
                "Completed",
                "Rejected"
            };

            if (string.IsNullOrWhiteSpace(status) ||
                !allowedStatuses.Contains(
                    status,
                    StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest("Invalid request status.");
            }

            var previousStatus = request.Status;
            var newStatus = allowedStatuses.First(
                s => s.Equals(status, StringComparison.OrdinalIgnoreCase));
            if (!string.Equals(previousStatus, newStatus, StringComparison.OrdinalIgnoreCase))
            {
                request.Status = newStatus;
                var userId = GetCurrentUserId() ?? 0;
                var changedBy = User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.Email) ?? "Authorised staff";
                _context.AidRequestHistories.Add(new AidRequestHistory
                {
                    AidRequestId = request.Id,
                    ChangedByUserId = userId,
                    ChangedByName = changedBy,
                    EventType = "Status Changed",
                    PreviousStatus = previousStatus,
                    NewStatus = newStatus,
                    Notes = "Status changed by authorised staff member."
                });
            }

            await _context.SaveChangesAsync();
            if (!string.Equals(previousStatus, newStatus, StringComparison.OrdinalIgnoreCase))
            {
                await _notificationQueue.QueueNotificationAsync(new NotificationQueueItem
                {
                    UserId = request.UserId,
                    Title = $"Aid request update: {request.RequestTitle}",
                    Message = $"Your request status changed from {previousStatus} to {newStatus}.",
                    NotificationType = "Aid Request Status"
                });
            }

            return Ok(request);
        }


        // GET: api/AidRequests/5/history
        [HttpGet("{id}/history")]
        public async Task<IActionResult> GetRequestHistory(int id)
        {
            var request = await _context.AidRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (request is null) return NotFound("Aid request not found.");
            if (!CanAccessRequest(request.UserId)) return Forbid();
            var history = await _context.AidRequestHistories.AsNoTracking()
                .Where(h => h.AidRequestId == id).OrderBy(h => h.CreatedAt).ToListAsync();
            return Ok(history);
        }

        // POST: api/AidRequests/5/feedback - only the owner can rate a completed request.
        [HttpPost("{id}/feedback")]
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> SubmitFeedback(int id, AidRequestFeedbackRequest feedback)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            var currentUserId = GetCurrentUserId();
            if (currentUserId is null) return Unauthorized();
            var request = await _context.AidRequests.FirstOrDefaultAsync(r => r.Id == id);
            if (request is null) return NotFound("Aid request not found.");
            if (request.UserId != currentUserId.Value) return Forbid();
            if (!string.Equals(request.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                return Conflict("Feedback can be submitted after the request is completed.");
            if (await _context.AidRequestFeedback.AnyAsync(f => f.AidRequestId == id))
                return Conflict("Feedback has already been submitted for this request.");
            var record = new AidRequestFeedback
            {
                AidRequestId = id,
                UserId = currentUserId.Value,
                Rating = feedback.Rating,
                Comments = feedback.Comments?.Trim() ?? string.Empty,
                SubmittedAt = DateTime.UtcNow
            };
            _context.AidRequestFeedback.Add(record);
            await _context.SaveChangesAsync();
            return Ok(record);
        }

        // DELETE: api/AidRequests/5
        [HttpDelete("{id}")]
        [Authorize(Roles = AppRoles.SystemAdministrators)]
        public async Task<IActionResult> DeleteAidRequest(int id)
        {
            var request = await _context.AidRequests.FindAsync(id);

            if (request == null)
                return NotFound("Aid request not found.");

            _context.AidRequests.Remove(request);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool CanAccessRequest(int requestUserId)
        {
            if (User.IsInRole("Admin") ||
                User.IsInRole(AppRoles.SystemAdministrator) ||
                User.IsInRole("Emergency Coordinator") ||
                User.IsInRole(AppRoles.IncidentCaseManager) ||
                User.IsInRole(AppRoles.ResourceLogisticsManager))
            {
                return true;
            }

            var currentUserId = GetCurrentUserId();

            return currentUserId.HasValue &&
                   currentUserId.Value == requestUserId;
        }

        private int? GetCurrentUserId()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (int.TryParse(userId, out int id))
                return id;

            return null;
        }
    }

    // DTO for creating an aid request
    public class CreateAidRequestDto
    {
        public string RequestTitle { get; set; } = string.Empty;
        public string RequestType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public int PeopleAffected { get; set; }
        public int? DisasterId { get; set; }
        public List<AidRequestItemDto> Items { get; set; } = new();
    }

    // DTO for updating an aid request
    public class UpdateAidRequestDto
    {
        public string RequestTitle { get; set; } = string.Empty;
        public string RequestType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public int PeopleAffected { get; set; }
        public int? DisasterId { get; set; }
        public List<AidRequestItemDto> Items { get; set; } = new();
    }

    // DTO for each requested resource
    public class AidRequestItemDto
    {
        public int ResourceId { get; set; }
        public int QuantityRequired { get; set; }
        public string Notes { get; set; } = string.Empty;
    }

    public sealed class AidRequestFeedbackRequest
    {
        [System.ComponentModel.DataAnnotations.Range(1, 5)] public int Rating { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(1500)] public string Comments { get; set; } = string.Empty;
    }
}
