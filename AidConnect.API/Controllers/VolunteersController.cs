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
    public class VolunteersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly VolunteerManagementService _volunteerService;

        public VolunteersController(
            ApplicationDbContext context,
            VolunteerManagementService volunteerService)
        {
            _context = context;
            _volunteerService = volunteerService;
        }

        // GET: api/Volunteers
        [HttpGet]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<IEnumerable<Volunteer>>> GetVolunteers()
        {
            return await _context.Volunteers
                .OrderBy(v => v.FullName)
                .ToListAsync();
        }

        // GET: api/Volunteers/my
        // Return only the volunteer profile linked to the signed-in Citizen account.
        [HttpGet("my")]
        [Authorize(Roles = "Citizen")]
        public async Task<ActionResult<Volunteer?>> GetMyVolunteerProfile()
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(email)) return Unauthorized();

            var volunteer = await _context.Volunteers.AsNoTracking()
                .FirstOrDefaultAsync(v => v.Email.ToLower() == email.ToLower());
            return Ok(volunteer);
        }

        // GET: api/Volunteers/5
        [HttpGet("{id}")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<Volunteer>> GetVolunteer(int id)
        {
            var volunteer = await _context.Volunteers.FindAsync(id);

            if (volunteer == null)
                return NotFound("Volunteer not found.");

            return volunteer;
        }

        // GET: api/Volunteers/verification/pending
        [HttpGet("verification/pending")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<IEnumerable<Volunteer>>> GetPendingVolunteers()
        {
            return await _context.Volunteers
                .Where(v => v.VerificationStatus == "Pending")
                .OrderBy(v => v.RegisteredAt)
                .ToListAsync();
        }

        // GET: api/Volunteers/verification/{status}
        [HttpGet("verification/{status}")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<IEnumerable<Volunteer>>> GetVolunteersByVerificationStatus(
            string status)
        {
            var allowedStatuses = new[]
            {
                "Pending",
                "Verified",
                "Rejected"
            };

            var matchedStatus = allowedStatuses.FirstOrDefault(
                s => s.Equals(status, StringComparison.OrdinalIgnoreCase));

            if (matchedStatus == null)
                return BadRequest("Invalid verification status.");

            return await _context.Volunteers
                .Where(v => v.VerificationStatus == matchedStatus)
                .ToListAsync();
        }

        // GET: api/Volunteers/eligible
        // Get active, verified and available volunteers
        [HttpGet("eligible")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<IEnumerable<Volunteer>>> GetEligibleVolunteers(
            [FromQuery] string? requiredSkill = null)
        {
            var volunteers = await _volunteerService
                .GetEligibleVolunteersAsync(requiredSkill);

            return Ok(volunteers);
        }

        // POST: api/Volunteers
        // Citizens can register as volunteers
        [HttpPost]
        [Authorize(Roles = "Citizen")]
        public async Task<ActionResult<Volunteer>> CreateVolunteer(Volunteer volunteer)
        {
            var signedInEmail = User.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(signedInEmail)) return Unauthorized();

            var account = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email.ToLower() == signedInEmail.ToLower());
            if (account is null) return Unauthorized();

            var normalizedEmail = account.Email.Trim().ToLowerInvariant();
            var emailExists = await _context.Volunteers
                .AnyAsync(v => v.Email.ToLower() == normalizedEmail);
            if (emailExists)
                return Conflict("A volunteer profile is already linked to this account.");

            volunteer.Id = 0;
            // The profile is bound to the authenticated Citizen account; client-supplied
            // names/emails and verification fields cannot impersonate another user.
            volunteer.FullName = account.FullName;
            volunteer.Email = normalizedEmail;
            volunteer.VerificationStatus = "Pending";
            volunteer.VerifiedBy = string.Empty;
            volunteer.VerifiedAt = null;
            volunteer.VerificationNotes = string.Empty;
            volunteer.RegisteredAt = DateTime.UtcNow;

            _context.Volunteers.Add(volunteer);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetVolunteer),
                new { id = volunteer.Id },
                volunteer);
        }

        // POST: api/Volunteers/assign-task
        // Assign a task to an eligible volunteer
        [HttpPost("assign-task")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<VolunteerTask>> AssignTask(
            [FromBody] AssignVolunteerTaskRequest request)
        {
            if (request == null)
                return BadRequest("Task details are required.");

            try
            {
                var volunteerTask = await _volunteerService.AssignTaskAsync(
                    request.VolunteerId,
                    request.TaskTitle,
                    request.Description,
                    request.Location,
                    request.DueDate,
                    request.Priority);

                return Ok(volunteerTask);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        // PUT: api/Volunteers/5
        [HttpPut("{id}")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<IActionResult> UpdateVolunteer(
            int id,
            Volunteer volunteer)
        {
            if (id != volunteer.Id)
                return BadRequest("Volunteer ID mismatch.");

            var existingVolunteer = await _context.Volunteers.FindAsync(id);

            if (existingVolunteer == null)
                return NotFound("Volunteer not found.");

            if (string.IsNullOrWhiteSpace(volunteer.FullName))
                return BadRequest("Full name is required.");

            if (string.IsNullOrWhiteSpace(volunteer.Email))
                return BadRequest("Email is required.");

            if (!IsValidEmail(volunteer.Email))
                return BadRequest("Invalid email address.");

            var normalizedEmail = volunteer.Email.Trim().ToLower();

            var emailExists = await _context.Volunteers.AnyAsync(v =>
                v.Id != id &&
                v.Email.ToLower() == normalizedEmail);

            if (emailExists)
                return Conflict("Another volunteer already uses this email.");

            existingVolunteer.FullName = volunteer.FullName;
            existingVolunteer.Email = normalizedEmail;
            existingVolunteer.PhoneNumber = volunteer.PhoneNumber;
            existingVolunteer.Address = volunteer.Address;
            existingVolunteer.Skills = volunteer.Skills;
            existingVolunteer.Availability = volunteer.Availability;
            existingVolunteer.Status = volunteer.Status;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // PUT: api/Volunteers/5/verify
        [HttpPut("{id}/verify")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<IActionResult> VerifyVolunteer(
            int id,
            [FromBody] VerificationRequest request)
        {
            var volunteer = await _context.Volunteers.FindAsync(id);

            if (volunteer == null)
                return NotFound("Volunteer not found.");

            if (request == null ||
                string.IsNullOrWhiteSpace(request.VerifiedBy))
                return BadRequest("Reviewer name is required.");

            if (volunteer.VerificationStatus != "Pending")
                return BadRequest("Only pending volunteers can be verified.");

            volunteer.VerificationStatus = "Verified";
            volunteer.VerifiedBy = request.VerifiedBy.Trim();
            volunteer.VerifiedAt = DateTime.UtcNow;
            volunteer.VerificationNotes = request.Notes?.Trim() ?? string.Empty;

            await _context.SaveChangesAsync();

            return Ok(volunteer);
        }

        // PUT: api/Volunteers/5/reject
        [HttpPut("{id}/reject")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<IActionResult> RejectVolunteer(
            int id,
            [FromBody] VerificationRequest request)
        {
            var volunteer = await _context.Volunteers.FindAsync(id);

            if (volunteer == null)
                return NotFound("Volunteer not found.");

            if (request == null ||
                string.IsNullOrWhiteSpace(request.VerifiedBy))
                return BadRequest("Reviewer name is required.");

            if (string.IsNullOrWhiteSpace(request.Notes))
                return BadRequest("A rejection reason is required.");

            if (volunteer.VerificationStatus != "Pending")
                return BadRequest("Only pending volunteers can be rejected.");

            volunteer.VerificationStatus = "Rejected";
            volunteer.VerifiedBy = request.VerifiedBy.Trim();
            volunteer.VerifiedAt = DateTime.UtcNow;
            volunteer.VerificationNotes = request.Notes.Trim();

            await _context.SaveChangesAsync();

            return Ok(volunteer);
        }

        // DELETE: api/Volunteers/5
        [HttpDelete("{id}")]
        [Authorize(Roles = AppRoles.SystemAdministrators)]
        public async Task<IActionResult> DeleteVolunteer(int id)
        {
            var volunteer = await _context.Volunteers.FindAsync(id);

            if (volunteer == null)
                return NotFound("Volunteer not found.");

            var hasTasks = await _context.VolunteerTasks
                .AnyAsync(t => t.VolunteerId == id);

            if (hasTasks)
            {
                return Conflict(
                    "This volunteer has assigned tasks and cannot be deleted.");
            }

            var hasAvailabilities = await _context.VolunteerAvailabilities
                .AnyAsync(a => a.VolunteerId == id);

            if (hasAvailabilities)
            {
                return Conflict(
                    "This volunteer has availability records and cannot be deleted.");
            }

            _context.Volunteers.Remove(volunteer);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private static bool IsValidEmail(string email)
        {
            try
            {
                var address = new System.Net.Mail.MailAddress(email);
                return address.Address == email.Trim();
            }
            catch
            {
                return false;
            }
        }
    }

    public class VerificationRequest
    {
        public string VerifiedBy { get; set; } = string.Empty;
        public string? Notes { get; set; }
    }

    public class AssignVolunteerTaskRequest
    {
        public int VolunteerId { get; set; }

        public string TaskTitle { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public DateTime? DueDate { get; set; }

        public string Priority { get; set; } = "Medium";
    }
}
