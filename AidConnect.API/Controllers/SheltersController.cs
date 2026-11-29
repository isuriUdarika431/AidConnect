using AidConnect.API.Security;

using AidConnect.API.Data;
using AidConnect.API.Models;
using AidConnect.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Data;

namespace AidConnect.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class SheltersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ShelterManagementService _shelterService;

        public SheltersController(
            ApplicationDbContext context,
            ShelterManagementService shelterService)
        {
            _context = context;
            _shelterService = shelterService;
        }

        // GET: api/Shelters
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Shelter>>> GetShelters()
        {
            return await _context.Shelters
                .AsNoTracking()
                .OrderBy(s => s.ShelterName)
                .ToListAsync();
        }

        // GET: api/Shelters/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Shelter>> GetShelter(int id)
        {
            var shelter = await _context.Shelters
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (shelter == null)
                return NotFound("Shelter not found.");

            return shelter;
        }

        // GET: api/Shelters/5/check-capacity?people=10
        [HttpGet("{id}/check-capacity")]
        public async Task<ActionResult<ShelterCapacityResult>> CheckCapacity(
            int id,
            [FromQuery] int people)
        {
            try
            {
                var result = await _shelterService.CheckCapacityAsync(
                    id, people);

                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // POST: api/Shelters
        // Only Admin and Emergency Coordinator can create shelters
        [HttpPost]
        [Authorize(Roles = AppRoles.ShelterManagers)]
        public async Task<ActionResult<Shelter>> CreateShelter(
            Shelter shelter)
        {
            if (string.IsNullOrWhiteSpace(shelter.ShelterName))
                return BadRequest("Shelter name is required.");

            if (string.IsNullOrWhiteSpace(shelter.Address))
                return BadRequest("Shelter address is required.");

            if (string.IsNullOrWhiteSpace(shelter.Location))
                return BadRequest("Shelter location is required.");

            if (shelter.TotalCapacity <= 0)
                return BadRequest(
                    "Total capacity must be greater than zero.");

            shelter.Id = 0;
            shelter.AvailableCapacity = shelter.TotalCapacity;
            shelter.CreatedAt = DateTime.UtcNow;

            _context.Shelters.Add(shelter);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetShelter),
                new { id = shelter.Id },
                shelter);
        }

        // PUT: api/Shelters/5
        // Only Admin and Emergency Coordinator can update shelters
        [HttpPut("{id}")]
        [Authorize(Roles = AppRoles.ShelterManagers)]
        public async Task<IActionResult> UpdateShelter(
            int id,
            Shelter shelter)
        {
            if (id != shelter.Id)
                return BadRequest("Shelter ID mismatch.");

            var existingShelter = await _context.Shelters
                .FirstOrDefaultAsync(s => s.Id == id);

            if (existingShelter == null)
                return NotFound("Shelter not found.");

            if (string.IsNullOrWhiteSpace(shelter.ShelterName))
                return BadRequest("Shelter name is required.");

            if (string.IsNullOrWhiteSpace(shelter.Address))
                return BadRequest("Shelter address is required.");

            if (string.IsNullOrWhiteSpace(shelter.Location))
                return BadRequest("Shelter location is required.");

            if (shelter.TotalCapacity <= 0)
                return BadRequest(
                    "Total capacity must be greater than zero.");

            int newAvailableCapacity;

            try
            {
                newAvailableCapacity =
                    _shelterService.CalculateAvailableCapacity(
                        existingShelter.TotalCapacity,
                        existingShelter.AvailableCapacity,
                        shelter.TotalCapacity);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }

            existingShelter.ShelterName = shelter.ShelterName;
            existingShelter.Address = shelter.Address;
            existingShelter.Location = shelter.Location;
            existingShelter.Latitude = shelter.Latitude;
            existingShelter.Longitude = shelter.Longitude;
            existingShelter.TotalCapacity = shelter.TotalCapacity;
            existingShelter.AvailableCapacity = newAvailableCapacity;
            existingShelter.ContactNumber = shelter.ContactNumber;
            existingShelter.Status = shelter.Status;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST: api/Shelters/5/registrations
        // Citizens can register for shelter accommodation
        [HttpPost("{id}/registrations")]
        [Authorize(Roles = "Citizen")]
        public async Task<ActionResult<ShelterRegistration>> RegisterForShelter(
            int id,
            [FromBody] ShelterRegistrationRequest request)
        {
            if (request == null || request.NumberOfPeople <= 0)
                return BadRequest(
                    "Number of people must be greater than zero.");

            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Unauthorized("Invalid user identity.");

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var shelter = await _context.Shelters
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (shelter == null)
                    return NotFound("Shelter not found.");

                if (shelter.Status != "Open")
                    return Conflict(
                        "This shelter is not currently open.");

                var capacityResult =
                    await _shelterService.CheckCapacityAsync(
                        id, request.NumberOfPeople);

                if (!capacityResult.IsAvailable)
                {
                    return Conflict(
                        $"Insufficient capacity. Available capacity: {shelter.AvailableCapacity}.");
                }

                var registration = new ShelterRegistration
                {
                    ShelterId = id,
                    UserId = userId,
                    NumberOfPeople = request.NumberOfPeople,
                    CheckInDate = DateTime.UtcNow,
                    Status = "Active",
                    Notes = request.Notes?.Trim() ?? string.Empty
                };

                shelter.AvailableCapacity -= request.NumberOfPeople;

                _context.ShelterRegistrations.Add(registration);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(registration);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // GET: api/Shelters/registrations/my
        // Citizens can view their own registrations
        [HttpGet("registrations/my")]
        [Authorize(Roles = "Citizen")]
        public async Task<ActionResult<IEnumerable<ShelterRegistration>>>
            GetMyRegistrations()
        {
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Unauthorized("Invalid user identity.");

            return await _context.ShelterRegistrations
                .AsNoTracking()
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CheckInDate)
                .ToListAsync();
        }

        // GET: api/Shelters/registrations
        // Admin and Emergency Coordinator can view all registrations
        [HttpGet("registrations")]
        [Authorize(Roles = AppRoles.ShelterManagers)]
        public async Task<ActionResult<IEnumerable<ShelterRegistration>>>
            GetAllRegistrations()
        {
            return await _context.ShelterRegistrations
                .AsNoTracking()
                .OrderByDescending(r => r.CheckInDate)
                .ToListAsync();
        }

        // PUT: api/Shelters/registrations/5/checkout
        // Registration owner or Admin/Coordinator can check out
        [HttpPut("registrations/{registrationId}/checkout")]
        public async Task<IActionResult> CheckOut(int registrationId)
        {
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Unauthorized("Invalid user identity.");

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var registration = await _context.ShelterRegistrations
                    .FirstOrDefaultAsync(r => r.Id == registrationId);

                if (registration == null)
                    return NotFound("Registration not found.");

                bool isAdminOrCoordinator =
                    User.IsInRole("Admin") ||
                    User.IsInRole(AppRoles.SystemAdministrator) ||
                    User.IsInRole("Emergency Coordinator") ||
                    User.IsInRole(AppRoles.ShelterAdministrator);

                if (!isAdminOrCoordinator &&
                    registration.UserId != userId)
                    return Forbid();

                if (registration.Status != "Active")
                    return BadRequest(
                        "This registration is not active.");

                var shelter = await _context.Shelters
                    .FirstOrDefaultAsync(
                        s => s.Id == registration.ShelterId);

                if (shelter == null)
                    return NotFound("Shelter not found.");

                registration.Status = "CheckedOut";
                registration.CheckOutDate = DateTime.UtcNow;

                shelter.AvailableCapacity +=
                    registration.NumberOfPeople;

                if (shelter.AvailableCapacity >
                    shelter.TotalCapacity)
                {
                    shelter.AvailableCapacity =
                        shelter.TotalCapacity;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(registration);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // DELETE: api/Shelters/5
        // Only Admin can delete shelters
        [HttpDelete("{id}")]
        [Authorize(Roles = AppRoles.SystemAdministrators)]
        public async Task<IActionResult> DeleteShelter(int id)
        {
            var shelter = await _context.Shelters
                .FirstOrDefaultAsync(s => s.Id == id);

            if (shelter == null)
                return NotFound("Shelter not found.");

            var hasRegistrations =
                await _context.ShelterRegistrations
                    .AnyAsync(r => r.ShelterId == id);

            if (hasRegistrations)
            {
                return Conflict(
                    "This shelter has registrations and cannot be deleted.");
            }

            _context.Shelters.Remove(shelter);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }

    public class ShelterRegistrationRequest
    {
        public int NumberOfPeople { get; set; }

        public string? Notes { get; set; }
    }
}
