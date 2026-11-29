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
    [Authorize(Roles = AppRoles.DonorManagers)]
    public class DonationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DonationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/Donations
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Donation>>> GetDonations()
        {
            return await _context.Donations
                .AsNoTracking()
                .OrderByDescending(d => d.DonationDate)
                .ToListAsync();
        }

        // GET: api/Donations/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Donation>> GetDonation(int id)
        {
            var donation = await _context.Donations
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);

            if (donation == null)
                return NotFound("Donation not found.");

            return Ok(donation);
        }

        // GET: api/Donations/donor/1
        [HttpGet("donor/{donorId}")]
        public async Task<ActionResult<IEnumerable<Donation>>> GetDonationsByDonor(int donorId)
        {
            var donorExists = await _context.Donors
                .AnyAsync(d => d.Id == donorId);

            if (!donorExists)
                return NotFound("Donor not found.");

            return await _context.Donations
                .AsNoTracking()
                .Where(d => d.DonorId == donorId)
                .OrderByDescending(d => d.DonationDate)
                .ToListAsync();
        }

        // POST: api/Donations
        [HttpPost]
        public async Task<ActionResult<Donation>> CreateDonation(Donation donation)
        {
            var donorExists = await _context.Donors
                .AnyAsync(d => d.Id == donation.DonorId);

            if (!donorExists)
                return BadRequest("Invalid donor ID.");

            if (string.IsNullOrWhiteSpace(donation.DonationType))
                return BadRequest("Donation type is required.");

            var type = donation.DonationType.Trim();

            if (type.Equals("Cash", StringComparison.OrdinalIgnoreCase))
            {
                if (!donation.Amount.HasValue || donation.Amount.Value <= 0)
                    return BadRequest("A valid amount is required for cash donations.");

                if (donation.Quantity.HasValue)
                    return BadRequest("Cash donations cannot have a quantity.");

                donation.Amount = donation.Amount.Value;
                donation.Quantity = null;
                donation.Unit = "";
                donation.Currency = string.IsNullOrWhiteSpace(donation.Currency)
                    ? "LKR"
                    : donation.Currency.Trim().ToUpperInvariant();
            }
            else if (type.Equals("Material", StringComparison.OrdinalIgnoreCase))
            {
                if (!donation.Quantity.HasValue || donation.Quantity.Value <= 0)
                    return BadRequest("A valid quantity is required for material donations.");

                if (string.IsNullOrWhiteSpace(donation.Unit))
                    return BadRequest("Unit is required for material donations.");

                if (donation.Amount.HasValue)
                    return BadRequest("Material donations cannot have an amount.");

                donation.Amount = null;
                donation.Currency = "";
                donation.Unit = donation.Unit.Trim();
            }
            else
            {
                return BadRequest("Donation type must be Cash or Material.");
            }

            donation.Id = 0;
            donation.DonationType = type;
            donation.Description = donation.Description?.Trim() ?? "";
            donation.Category = donation.Category?.Trim() ?? "";
            donation.Status = "Pending";
            donation.Notes = donation.Notes?.Trim() ?? "";
            donation.DonationDate = DateTime.UtcNow;

            _context.Donations.Add(donation);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetDonation),
                new { id = donation.Id },
                donation);
        }

        // PUT: api/Donations/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDonation(int id, Donation updatedDonation)
        {
            var donation = await _context.Donations.FindAsync(id);

            if (donation == null)
                return NotFound("Donation not found.");

            if (string.IsNullOrWhiteSpace(updatedDonation.DonationType))
                return BadRequest("Donation type is required.");

            var type = updatedDonation.DonationType.Trim();

            var allocations = _context.DonationAllocations
                .Where(a => a.DonationId == id && a.Status != "Cancelled");

            if (type.Equals("Cash", StringComparison.OrdinalIgnoreCase))
            {
                if (!updatedDonation.Amount.HasValue ||
                    updatedDonation.Amount.Value <= 0)
                    return BadRequest("A valid amount is required for cash donations.");

                if (updatedDonation.Quantity.HasValue)
                    return BadRequest("Cash donations cannot have a quantity.");

                if (donation.DonationType != "Cash")
                {
                    var existingAllocations = await allocations.AnyAsync();

                    if (existingAllocations)
                        return BadRequest("Donation type cannot be changed after allocations have been made.");
                }

                var allocatedAmount = await allocations
                    .SumAsync(a => a.AmountAllocated ?? 0);

                if (updatedDonation.Amount.Value < allocatedAmount)
                    return BadRequest("Donation amount cannot be less than the already allocated amount.");

                donation.Amount = updatedDonation.Amount.Value;
                donation.Currency = string.IsNullOrWhiteSpace(updatedDonation.Currency)
                    ? "LKR"
                    : updatedDonation.Currency.Trim().ToUpperInvariant();

                donation.Quantity = null;
                donation.Unit = "";
            }
            else if (type.Equals("Material", StringComparison.OrdinalIgnoreCase))
            {
                if (!updatedDonation.Quantity.HasValue ||
                    updatedDonation.Quantity.Value <= 0)
                    return BadRequest("A valid quantity is required for material donations.");

                if (string.IsNullOrWhiteSpace(updatedDonation.Unit))
                    return BadRequest("Unit is required for material donations.");

                if (updatedDonation.Amount.HasValue)
                    return BadRequest("Material donations cannot have an amount.");

                if (donation.DonationType != "Material")
                {
                    var existingAllocations = await allocations.AnyAsync();

                    if (existingAllocations)
                        return BadRequest("Donation type cannot be changed after allocations have been made.");
                }

                var allocatedQuantity = await allocations
                    .SumAsync(a => a.QuantityAllocated ?? 0);

                if (updatedDonation.Quantity.Value < allocatedQuantity)
                    return BadRequest("Donation quantity cannot be less than the already allocated quantity.");

                donation.Quantity = updatedDonation.Quantity.Value;
                donation.Unit = updatedDonation.Unit.Trim();

                donation.Amount = null;
                donation.Currency = "";
            }
            else
            {
                return BadRequest("Donation type must be Cash or Material.");
            }

            donation.DonationType = type;
            donation.Description = updatedDonation.Description?.Trim() ?? "";
            donation.Category = updatedDonation.Category?.Trim() ?? "";
            donation.Notes = updatedDonation.Notes?.Trim() ?? "";

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // PUT: api/Donations/5/status
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateDonationStatus(int id, [FromBody] string status)
        {
            var donation = await _context.Donations.FindAsync(id);

            if (donation == null)
                return NotFound("Donation not found.");

            var allowedStatuses = new[]
            {
                "Pending",
                "Received",
                "Allocated",
                "Rejected"
            };

            if (string.IsNullOrWhiteSpace(status) ||
                !allowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
                return BadRequest("Invalid status. Use Pending, Received, Allocated or Rejected.");

            var newStatus = allowedStatuses.First(
                s => s.Equals(status, StringComparison.OrdinalIgnoreCase));

            var hasAllocations = await _context.DonationAllocations
                .AnyAsync(a => a.DonationId == id && a.Status != "Cancelled");

            if (hasAllocations && (newStatus == "Pending" || newStatus == "Rejected"))
                return BadRequest("A donation with active allocations cannot be set to Pending or Rejected.");

            if (newStatus == "Allocated" && !hasAllocations)
                return BadRequest("A donation must have at least one active allocation before it can be marked as Allocated.");

            donation.Status = newStatus;

            await _context.SaveChangesAsync();

            return Ok(donation);
        }

        // DELETE: api/Donations/5
        [HttpDelete("{id}")]
        [Authorize(Roles = AppRoles.SystemAdministrators)]
        public async Task<IActionResult> DeleteDonation(int id)
        {
            var donation = await _context.Donations.FindAsync(id);

            if (donation == null)
                return NotFound("Donation not found.");

            var hasAllocations = await _context.DonationAllocations
                .AnyAsync(a => a.DonationId == id);

            if (hasAllocations)
                return BadRequest("This donation cannot be deleted because allocation records exist.");

            _context.Donations.Remove(donation);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
