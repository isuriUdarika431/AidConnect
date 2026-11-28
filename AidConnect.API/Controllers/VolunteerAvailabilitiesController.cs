using AidConnect.API.Security;

using AidConnect.API.Data;
using AidConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AidConnect.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class VolunteerAvailabilitiesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public VolunteerAvailabilitiesController(ApplicationDbContext context)
        {
            _context = context;
        }


        [HttpGet("my")]
        [Authorize(Roles = "Citizen")]
        public async Task<ActionResult<IEnumerable<VolunteerAvailability>>> GetMyAvailability()
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(email)) return Unauthorized();
            var volunteer = await _context.Volunteers.AsNoTracking()
                .FirstOrDefaultAsync(v => v.Email.ToLower() == email.ToLower());
            if (volunteer == null) return Ok(Array.Empty<VolunteerAvailability>());
            return Ok(await _context.VolunteerAvailabilities.AsNoTracking()
                .Where(a => a.VolunteerId == volunteer.Id)
                .OrderBy(a => a.AvailableDate).ToListAsync());
        }

        [HttpPost("my")]
        [Authorize(Roles = "Citizen")]
        public async Task<ActionResult<VolunteerAvailability>> CreateMyAvailability(VolunteerAvailability availability)
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(email)) return Unauthorized();
            var volunteer = await _context.Volunteers
                .FirstOrDefaultAsync(v => v.Email.ToLower() == email.ToLower());
            if (volunteer == null) return BadRequest("Register as a volunteer before adding availability.");
            if (availability.StartTime >= availability.EndTime)
                return BadRequest("End time must be after start time.");
            if (availability.AvailableDate.Date < DateTime.UtcNow.Date)
                return BadRequest("Available date cannot be in the past.");
            var overlaps = await _context.VolunteerAvailabilities.AnyAsync(a =>
                a.VolunteerId == volunteer.Id && a.AvailableDate.Date == availability.AvailableDate.Date &&
                a.IsAvailable && availability.IsAvailable &&
                availability.StartTime < a.EndTime && availability.EndTime > a.StartTime);
            if (overlaps) return Conflict("This availability overlaps with an existing availability record.");
            availability.Id = 0;
            availability.VolunteerId = volunteer.Id;
            availability.CreatedAt = DateTime.UtcNow;
            _context.VolunteerAvailabilities.Add(availability);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetAvailability), new { id = availability.Id }, availability);
        }

        // Get all availability records
        [HttpGet]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<IEnumerable<VolunteerAvailability>>> GetAvailabilities()
        {
            return await _context.VolunteerAvailabilities
                .AsNoTracking()
                .ToListAsync();
        }

        // Get availability by ID
        [HttpGet("{id}")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<VolunteerAvailability>> GetAvailability(int id)
        {
            var availability = await _context.VolunteerAvailabilities
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (availability == null)
                return NotFound("Availability record not found.");

            return Ok(availability);
        }

        // Get availability records for a volunteer
        [HttpGet("volunteer/{volunteerId}")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<IEnumerable<VolunteerAvailability>>> GetVolunteerAvailabilities(int volunteerId)
        {
            var volunteer = await _context.Volunteers.FindAsync(volunteerId);

            if (volunteer == null)
                return NotFound("Volunteer not found.");

            var availabilities = await _context.VolunteerAvailabilities
                .AsNoTracking()
                .Where(a => a.VolunteerId == volunteerId)
                .ToListAsync();

            return Ok(availabilities);
        }

        // Add availability
        [HttpPost]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<VolunteerAvailability>> CreateAvailability(
            VolunteerAvailability availability)
        {
            var volunteer = await _context.Volunteers.FindAsync(availability.VolunteerId);

            if (volunteer == null)
                return BadRequest("Invalid volunteer ID.");

            if (availability.StartTime >= availability.EndTime)
                return BadRequest("End time must be after start time.");

            if (availability.AvailableDate.Date < DateTime.UtcNow.Date)
                return BadRequest("Available date cannot be in the past.");

            var hasOverlap = await _context.VolunteerAvailabilities.AnyAsync(a =>
                a.VolunteerId == availability.VolunteerId &&
                a.AvailableDate.Date == availability.AvailableDate.Date &&
                a.IsAvailable &&
                availability.IsAvailable &&
                availability.StartTime < a.EndTime &&
                availability.EndTime > a.StartTime);

            if (hasOverlap)
                return Conflict("This availability overlaps with an existing availability record.");

            availability.Id = 0;
            availability.CreatedAt = DateTime.UtcNow;

            _context.VolunteerAvailabilities.Add(availability);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetAvailability),
                new { id = availability.Id },
                availability);
        }

        // Update availability
        [HttpPut("{id}")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<IActionResult> UpdateAvailability(
            int id, VolunteerAvailability availability)
        {
            if (id != availability.Id)
                return BadRequest("Availability ID mismatch.");

            var existingAvailability =
                await _context.VolunteerAvailabilities.FindAsync(id);

            if (existingAvailability == null)
                return NotFound("Availability record not found.");

            var volunteer = await _context.Volunteers.FindAsync(availability.VolunteerId);

            if (volunteer == null)
                return BadRequest("Invalid volunteer ID.");

            if (availability.StartTime >= availability.EndTime)
                return BadRequest("End time must be after start time.");

            if (availability.AvailableDate.Date < DateTime.UtcNow.Date)
                return BadRequest("Available date cannot be in the past.");

            var hasOverlap = await _context.VolunteerAvailabilities.AnyAsync(a =>
                a.Id != id &&
                a.VolunteerId == availability.VolunteerId &&
                a.AvailableDate.Date == availability.AvailableDate.Date &&
                a.IsAvailable &&
                availability.IsAvailable &&
                availability.StartTime < a.EndTime &&
                availability.EndTime > a.StartTime);

            if (hasOverlap)
                return Conflict("This availability overlaps with an existing availability record.");

            existingAvailability.VolunteerId = availability.VolunteerId;
            existingAvailability.AvailableDate = availability.AvailableDate;
            existingAvailability.StartTime = availability.StartTime;
            existingAvailability.EndTime = availability.EndTime;
            existingAvailability.IsAvailable = availability.IsAvailable;
            existingAvailability.Notes = availability.Notes;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Delete availability
        [HttpDelete("{id}")]
        [Authorize(Roles = AppRoles.SystemAdministrators)]
        public async Task<IActionResult> DeleteAvailability(int id)
        {
            var availability =
                await _context.VolunteerAvailabilities.FindAsync(id);

            if (availability == null)
                return NotFound("Availability record not found.");

            _context.VolunteerAvailabilities.Remove(availability);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}


