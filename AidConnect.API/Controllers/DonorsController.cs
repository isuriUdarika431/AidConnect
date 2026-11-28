using AidConnect.API.Security;

using AidConnect.API.Data;
using AidConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;

namespace AidConnect.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = AppRoles.DonorManagers)]
    public class DonorsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DonorsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/Donors
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Donor>>> GetDonors()
        {
            return await _context.Donors
                .AsNoTracking()
                .OrderByDescending(d => d.RegisteredAt)
                .ToListAsync();
        }

        // GET: api/Donors/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Donor>> GetDonor(int id)
        {
            var donor = await _context.Donors
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);

            if (donor == null)
            {
                return NotFound("Donor not found.");
            }

            return donor;
        }

        // POST: api/Donors
        [HttpPost]
        public async Task<ActionResult<Donor>> CreateDonor(Donor donor)
        {
            if (string.IsNullOrWhiteSpace(donor.FullName))
            {
                return BadRequest("Full name is required.");
            }

            if (string.IsNullOrWhiteSpace(donor.Email))
            {
                return BadRequest("Email is required.");
            }

            var email = donor.Email.Trim().ToLowerInvariant();

            try
            {
                _ = new MailAddress(email);
            }
            catch (FormatException)
            {
                return BadRequest("Please provide a valid email address.");
            }

            var emailExists = await _context.Donors
                .AnyAsync(d => d.Email.ToLower() == email);

            if (emailExists)
            {
                return Conflict("A donor with this email already exists.");
            }

            var donorType = string.IsNullOrWhiteSpace(donor.DonorType)
                ? "Individual"
                : donor.DonorType.Trim();

            if (!new[] { "Individual", "Organization" }
                .Contains(donorType, StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest("Donor type must be Individual or Organization.");
            }

            donor.Id = 0;
            donor.FullName = donor.FullName.Trim();
            donor.Email = email;
            donor.PhoneNumber = donor.PhoneNumber?.Trim() ?? "";
            donor.Address = donor.Address?.Trim() ?? "";
            donor.DonorType = donorType;
            donor.Status = "Active";
            donor.RegisteredAt = DateTime.UtcNow;

            _context.Donors.Add(donor);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetDonor),
                new { id = donor.Id },
                donor);
        }

        // PUT: api/Donors/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDonor(
            int id, Donor updatedDonor)
        {
            var donor = await _context.Donors.FindAsync(id);

            if (donor == null)
            {
                return NotFound("Donor not found.");
            }

            if (string.IsNullOrWhiteSpace(updatedDonor.FullName))
            {
                return BadRequest("Full name is required.");
            }

            if (string.IsNullOrWhiteSpace(updatedDonor.Email))
            {
                return BadRequest("Email is required.");
            }

            var email = updatedDonor.Email.Trim().ToLowerInvariant();

            try
            {
                _ = new MailAddress(email);
            }
            catch (FormatException)
            {
                return BadRequest("Please provide a valid email address.");
            }

            var emailExists = await _context.Donors
                .AnyAsync(d => d.Id != id &&
                               d.Email.ToLower() == email);

            if (emailExists)
            {
                return Conflict("Another donor already uses this email.");
            }

            var donorType = updatedDonor.DonorType?.Trim();

            if (string.IsNullOrWhiteSpace(donorType) ||
                !new[] { "Individual", "Organization" }
                    .Contains(donorType, StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest("Donor type must be Individual or Organization.");
            }

            var status = updatedDonor.Status?.Trim();

            if (string.IsNullOrWhiteSpace(status) ||
                !new[] { "Active", "Inactive" }
                    .Contains(status, StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest("Status must be Active or Inactive.");
            }

            donor.FullName = updatedDonor.FullName.Trim();
            donor.Email = email;
            donor.PhoneNumber = updatedDonor.PhoneNumber?.Trim() ?? "";
            donor.Address = updatedDonor.Address?.Trim() ?? "";
            donor.DonorType = donorType;
            donor.Status = status;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/Donors/5
        [HttpDelete("{id}")]
        [Authorize(Roles = AppRoles.SystemAdministrators)]
        public async Task<IActionResult> DeleteDonor(int id)
        {
            var donor = await _context.Donors.FindAsync(id);

            if (donor == null)
            {
                return NotFound("Donor not found.");
            }

            var hasDonations = await _context.Donations
                .AnyAsync(d => d.DonorId == id);

            if (hasDonations)
            {
                return BadRequest(
                    "This donor has donation records and cannot be deleted.");
            }

            _context.Donors.Remove(donor);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}

