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
    public class VolunteerTasksController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public VolunteerTasksController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Get all volunteer tasks
        [HttpGet]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<IEnumerable<VolunteerTask>>> GetTasks()
        {
            return await _context.VolunteerTasks
                .AsNoTracking()
                .ToListAsync();
        }


        // A signed-in Citizen sees only tasks assigned to their own volunteer profile.
        [HttpGet("my")]
        [Authorize(Roles = "Citizen")]
        public async Task<ActionResult<IEnumerable<VolunteerTask>>> GetMyTasks()
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(email)) return Unauthorized();

            var volunteer = await _context.Volunteers.AsNoTracking()
                .FirstOrDefaultAsync(v => v.Email.ToLower() == email.ToLower());
            if (volunteer == null) return Ok(Array.Empty<VolunteerTask>());

            var tasks = await _context.VolunteerTasks.AsNoTracking()
                .Where(t => t.VolunteerId == volunteer.Id)
                .OrderByDescending(t => t.AssignedDate)
                .ToListAsync();
            return Ok(tasks);
        }

        // Get task by ID
        [HttpGet("{id}")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<VolunteerTask>> GetTask(int id)
        {
            var task = await _context.VolunteerTasks
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null)
                return NotFound("Task not found.");

            return Ok(task);
        }

        // Get tasks assigned to a specific volunteer
        [HttpGet("volunteer/{volunteerId}")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<IEnumerable<VolunteerTask>>> GetVolunteerTasks(int volunteerId)
        {
            var volunteer = await _context.Volunteers.FindAsync(volunteerId);

            if (volunteer == null)
                return NotFound("Volunteer not found.");

            var tasks = await _context.VolunteerTasks
                .AsNoTracking()
                .Where(t => t.VolunteerId == volunteerId)
                .ToListAsync();

            return Ok(tasks);
        }

        // Assign a task to a volunteer
        [HttpPost]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<ActionResult<VolunteerTask>> CreateTask(VolunteerTask task)
        {
            var volunteer = await _context.Volunteers.FindAsync(task.VolunteerId);

            if (volunteer == null)
                return BadRequest("Invalid volunteer ID.");

            if (string.IsNullOrWhiteSpace(task.TaskTitle))
                return BadRequest("Task title is required.");

            if (string.IsNullOrWhiteSpace(task.Location))
                return BadRequest("Task location is required.");

            if (task.DueDate.HasValue &&
                task.DueDate.Value < DateTime.UtcNow)
                return BadRequest("Due date cannot be in the past.");

            task.Id = 0;
            task.AssignedDate = DateTime.UtcNow;
            task.Status = "Assigned";
            task.AcceptedAt = null;
            task.CompletedAt = null;

            _context.VolunteerTasks.Add(task);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetTask),
                new { id = task.Id },
                task);
        }

        // Update a task
        [HttpPut("{id}")]
        [Authorize(Roles = AppRoles.VolunteerManagers)]
        public async Task<IActionResult> UpdateTask(int id, VolunteerTask task)
        {
            if (id != task.Id)
                return BadRequest("Task ID mismatch.");

            var existingTask = await _context.VolunteerTasks.FindAsync(id);

            if (existingTask == null)
                return NotFound("Task not found.");

            var volunteer = await _context.Volunteers.FindAsync(task.VolunteerId);

            if (volunteer == null)
                return BadRequest("Invalid volunteer ID.");

            if (string.IsNullOrWhiteSpace(task.TaskTitle))
                return BadRequest("Task title is required.");

            if (string.IsNullOrWhiteSpace(task.Location))
                return BadRequest("Task location is required.");

            if (task.DueDate.HasValue &&
                task.DueDate.Value < DateTime.UtcNow)
                return BadRequest("Due date cannot be in the past.");

            if (existingTask.Status == "Completed")
                return BadRequest("Completed tasks cannot be updated.");

            existingTask.VolunteerId = task.VolunteerId;
            existingTask.TaskTitle = task.TaskTitle;
            existingTask.Description = task.Description;
            existingTask.Location = task.Location;
            existingTask.DueDate = task.DueDate;
            existingTask.Priority = task.Priority;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Accept a task
        [HttpPut("{id}/accept")]
        [Authorize(Roles = AppRoles.VolunteerTaskActors)]
        public async Task<IActionResult> AcceptTask(int id)
        {
            var task = await _context.VolunteerTasks.FindAsync(id);

            if (task == null)
                return NotFound("Task not found.");

            if (task.Status != "Assigned")
                return BadRequest("Only assigned tasks can be accepted.");

            if (User.IsInRole("Citizen") && !await IsCurrentCitizenAssignedAsync(task))
                return Forbid();

            task.Status = "Accepted";
            task.AcceptedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(task);
        }

        // Mark a task as completed
        [HttpPut("{id}/complete")]
        [Authorize(Roles = AppRoles.VolunteerTaskActors)]
        public async Task<IActionResult> CompleteTask(int id)
        {
            var task = await _context.VolunteerTasks.FindAsync(id);

            if (task == null)
                return NotFound("Task not found.");

            if (task.Status != "Accepted")
                return BadRequest("Only accepted tasks can be completed.");

            if (User.IsInRole("Citizen") && !await IsCurrentCitizenAssignedAsync(task))
                return Forbid();

            task.Status = "Completed";
            task.CompletedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(task);
        }

        private async Task<bool> IsCurrentCitizenAssignedAsync(VolunteerTask task)
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(email)) return false;
            return await _context.Volunteers.AnyAsync(v =>
                v.Id == task.VolunteerId && v.Email.ToLower() == email.ToLower());
        }

        // Delete a task
        [HttpDelete("{id}")]
        [Authorize(Roles = AppRoles.SystemAdministrators)]
        public async Task<IActionResult> DeleteTask(int id)
        {
            var task = await _context.VolunteerTasks.FindAsync(id);

            if (task == null)
                return NotFound("Task not found.");

            _context.VolunteerTasks.Remove(task);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}


