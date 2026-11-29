
using AidConnect.API.Data;
using AidConnect.API.Models;
using Microsoft.EntityFrameworkCore;

namespace AidConnect.API.Services
{
    public class VolunteerManagementService
    {
        private readonly ApplicationDbContext _context;

        public VolunteerManagementService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Volunteer>> GetEligibleVolunteersAsync(
            string? requiredSkill = null)
        {
            var query = _context.Volunteers
                .AsNoTracking()
                .Where(v =>
                    v.Status == "Active" &&
                    v.VerificationStatus == "Verified" &&
                    v.Availability == "Available");

            if (!string.IsNullOrWhiteSpace(requiredSkill))
            {
                query = query.Where(v =>
                    EF.Functions.Like(
                        v.Skills,
                        $"%{requiredSkill}%"));
            }

            return await query
                .OrderBy(v => v.FullName)
                .ToListAsync();
        }

        public async Task<VolunteerTask> AssignTaskAsync(
            int volunteerId,
            string taskTitle,
            string description,
            string location,
            DateTime? dueDate,
            string priority)
        {
            if (string.IsNullOrWhiteSpace(taskTitle))
                throw new ArgumentException("Task title is required.");

            if (string.IsNullOrWhiteSpace(location))
                throw new ArgumentException("Task location is required.");

            var volunteer = await _context.Volunteers
                .FirstOrDefaultAsync(v => v.Id == volunteerId);

            if (volunteer == null)
                throw new KeyNotFoundException("Volunteer not found.");

            if (volunteer.Status != "Active" ||
                volunteer.VerificationStatus != "Verified" ||
                volunteer.Availability != "Available")
            {
                throw new InvalidOperationException(
                    "This volunteer is not eligible for task assignment.");
            }

            var validPriorities = new[] { "Low", "Medium", "High", "Critical" };

            if (!validPriorities.Contains(priority))
                throw new ArgumentException("Invalid task priority.");

            if (dueDate.HasValue && dueDate.Value < DateTime.UtcNow)
                throw new ArgumentException("Due date cannot be in the past.");

            var volunteerTask = new VolunteerTask
            {
                VolunteerId = volunteerId,
                TaskTitle = taskTitle.Trim(),
                Description = description?.Trim() ?? string.Empty,
                Location = location.Trim(),
                AssignedDate = DateTime.UtcNow,
                DueDate = dueDate,
                Priority = priority,
                Status = "Assigned"
            };

            _context.VolunteerTasks.Add(volunteerTask);
            await _context.SaveChangesAsync();

            return volunteerTask;
        }
    }
}
