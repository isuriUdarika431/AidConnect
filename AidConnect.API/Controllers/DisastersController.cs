using AidConnect.API.Security;

using AidConnect.API.Data;
using AidConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AidConnect.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DisastersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DisastersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/Disasters
        // Any authenticated user can view disasters
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Disaster>>> GetDisasters()
        {
            return await _context.Disasters
                .AsNoTracking()
                .OrderByDescending(d => d.Id)
                .ToListAsync();
        }

        // GET: api/Disasters/2
        // Any authenticated user can view a disaster
        [HttpGet("{id}")]
        public async Task<ActionResult<Disaster>> GetDisaster(int id)
        {
            var disaster = await _context.Disasters
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);

            if (disaster == null)
                return NotFound("Disaster not found.");

            return disaster;
        }

        // GET: api/Disasters/2/aid-requests
        // Admin and Emergency Coordinators can view related aid requests
        [HttpGet("{id}/aid-requests")]
        [Authorize(Roles = AppRoles.CrisisManagers)]
        public async Task<ActionResult<IEnumerable<AidRequest>>>
            GetDisasterAidRequests(int id)
        {
            var disasterExists = await _context.Disasters
                .AnyAsync(d => d.Id == id);

            if (!disasterExists)
                return NotFound("Disaster not found.");

            var requests = await _context.AidRequests
                .AsNoTracking()
                .Where(r => r.DisasterId == id)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return Ok(requests);
        }

        // GET: api/Disasters/2/aid-request-summary
        // Admin and Emergency Coordinators can view request summary
        [HttpGet("{id}/aid-request-summary")]
        [Authorize(Roles = AppRoles.CrisisManagers)]
        public async Task<ActionResult<DisasterAidRequestSummary>>
            GetDisasterAidRequestSummary(int id)
        {
            var disaster = await _context.Disasters
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);

            if (disaster == null)
                return NotFound("Disaster not found.");

            var requests = _context.AidRequests
                .Where(r => r.DisasterId == id);

            var summary = new DisasterAidRequestSummary
            {
                DisasterId = disaster.Id,
                DisasterTitle = disaster.Title,
                TotalRequests = await requests.CountAsync(),
                PendingRequests = await requests.CountAsync(
                    r => r.Status == "Pending"),
                UnderReviewRequests = await requests.CountAsync(
                    r => r.Status == "Under Review"),
                ApprovedRequests = await requests.CountAsync(
                    r => r.Status == "Approved"),
                InProgressRequests = await requests.CountAsync(
                    r => r.Status == "In Progress"),
                CompletedRequests = await requests.CountAsync(
                    r => r.Status == "Completed"),
                RejectedRequests = await requests.CountAsync(
                    r => r.Status == "Rejected"),
                TotalPeopleAffected = await requests.SumAsync(
                    r => (int?)r.PeopleAffected) ?? 0
            };

            return Ok(summary);
        }

        // POST: api/Disasters
        // Only Emergency Coordinators and Admins can create disasters
        [HttpPost]
        [Authorize(Roles = AppRoles.CrisisManagers)]
        public async Task<ActionResult<Disaster>> CreateDisaster(
            Disaster disaster)
        {
            if (string.IsNullOrWhiteSpace(disaster.Title))
                return BadRequest("Disaster title is required.");

            if (string.IsNullOrWhiteSpace(disaster.DisasterType))
                return BadRequest("Disaster type is required.");

            if (string.IsNullOrWhiteSpace(disaster.Location))
                return BadRequest("Disaster location is required.");

            disaster.Id = 0;

            _context.Disasters.Add(disaster);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetDisaster),
                new { id = disaster.Id },
                disaster);
        }

        // PUT: api/Disasters/2
        // Only Emergency Coordinators and Admins can update disasters
        [HttpPut("{id}")]
        [Authorize(Roles = AppRoles.CrisisManagers)]
        public async Task<IActionResult> UpdateDisaster(
            int id,
            Disaster disaster)
        {
            if (id != disaster.Id)
                return BadRequest("Disaster ID mismatch.");

            var existingDisaster = await _context.Disasters
                .FindAsync(id);

            if (existingDisaster == null)
                return NotFound("Disaster not found.");

            if (string.IsNullOrWhiteSpace(disaster.Title))
                return BadRequest("Disaster title is required.");

            if (string.IsNullOrWhiteSpace(disaster.DisasterType))
                return BadRequest("Disaster type is required.");

            if (string.IsNullOrWhiteSpace(disaster.Location))
                return BadRequest("Disaster location is required.");

            existingDisaster.Title = disaster.Title;
            existingDisaster.DisasterType = disaster.DisasterType;
            existingDisaster.Description = disaster.Description;
            existingDisaster.Location = disaster.Location;
            existingDisaster.Latitude = disaster.Latitude;
            existingDisaster.Longitude = disaster.Longitude;
            existingDisaster.Severity = disaster.Severity;
            existingDisaster.Status = disaster.Status;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/Disasters/2
        // Only Admins can delete disasters
        // Prevent deletion when related aid requests exist
        [HttpDelete("{id}")]
        [Authorize(Roles = AppRoles.SystemAdministrators)]
        public async Task<IActionResult> DeleteDisaster(int id)
        {
            var disaster = await _context.Disasters
                .FindAsync(id);

            if (disaster == null)
                return NotFound("Disaster not found.");

            var hasAidRequests = await _context.AidRequests
                .AnyAsync(r => r.DisasterId == id);

            if (hasAidRequests)
            {
                return Conflict(
                    "This disaster has related aid requests and cannot be deleted.");
            }

            _context.Disasters.Remove(disaster);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }

    public class DisasterAidRequestSummary
    {
        public int DisasterId { get; set; }

        public string DisasterTitle { get; set; } = string.Empty;

        public int TotalRequests { get; set; }

        public int PendingRequests { get; set; }

        public int UnderReviewRequests { get; set; }

        public int ApprovedRequests { get; set; }

        public int InProgressRequests { get; set; }

        public int CompletedRequests { get; set; }

        public int RejectedRequests { get; set; }

        public int TotalPeopleAffected { get; set; }
    }
}
