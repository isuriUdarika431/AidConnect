
using AidConnect.API.Data;
using AidConnect.API.Models;
using Microsoft.EntityFrameworkCore;

namespace AidConnect.API.Services
{
    public class ShelterManagementService
    {
        private readonly ApplicationDbContext _context;

        public ShelterManagementService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Check available shelter capacity
        public async Task<ShelterCapacityResult> CheckCapacityAsync(
            int shelterId,
            int numberOfPeople)
        {
            if (numberOfPeople <= 0)
                throw new ArgumentException(
                    "Number of people must be greater than zero.");

            var shelter = await _context.Shelters
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == shelterId);

            if (shelter == null)
                throw new KeyNotFoundException("Shelter not found.");

            bool isAvailable =
                shelter.Status == "Open" &&
                shelter.AvailableCapacity >= numberOfPeople;

            return new ShelterCapacityResult
            {
                ShelterId = shelter.Id,
                ShelterName = shelter.ShelterName,
                TotalCapacity = shelter.TotalCapacity,
                AvailableCapacity = shelter.AvailableCapacity,
                RequestedPeople = numberOfPeople,
                IsAvailable = isAvailable,
                Message = isAvailable
                    ? "Sufficient shelter capacity is available."
                    : shelter.Status != "Open"
                        ? "This shelter is not currently open."
                        : "Insufficient shelter capacity."
            };
        }

        // Calculate currently occupied capacity
        public async Task<int> GetOccupiedCapacityAsync(int shelterId)
        {
            var shelter = await _context.Shelters
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == shelterId);

            if (shelter == null)
                throw new KeyNotFoundException("Shelter not found.");

            return await _context.ShelterRegistrations
                .Where(r =>
                    r.ShelterId == shelterId &&
                    r.Status == "Active")
                .SumAsync(r => (int?)r.NumberOfPeople) ?? 0;
        }

        // Calculate available capacity after changing total capacity
        public int CalculateAvailableCapacity(
            int totalCapacity,
            int currentAvailableCapacity,
            int newTotalCapacity)
        {
            if (totalCapacity < 0 || currentAvailableCapacity < 0)
                throw new ArgumentException(
                    "Capacity values cannot be negative.");

            if (newTotalCapacity <= 0)
                throw new ArgumentException(
                    "New total capacity must be greater than zero.");

            int occupiedCapacity =
                totalCapacity - currentAvailableCapacity;

            if (occupiedCapacity < 0)
                throw new InvalidOperationException(
                    "Invalid shelter capacity information.");

            if (newTotalCapacity < occupiedCapacity)
                throw new InvalidOperationException(
                    "New capacity cannot be less than occupied capacity.");

            return newTotalCapacity - occupiedCapacity;
        }
    }

    public class ShelterCapacityResult
    {
        public int ShelterId { get; set; }

        public string ShelterName { get; set; } = string.Empty;

        public int TotalCapacity { get; set; }

        public int AvailableCapacity { get; set; }

        public int RequestedPeople { get; set; }

        public bool IsAvailable { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
