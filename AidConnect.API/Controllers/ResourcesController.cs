using AidConnect.API.Security;

using AidConnect.API.Data;
using AidConnect.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace AidConnect.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ResourcesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ResourcesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/Resources
        // All authenticated users can view resources
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Resource>>> GetResources()
        {
            return await _context.Resources
                .OrderBy(r => r.ResourceName)
                .ToListAsync();
        }

        // GET: api/Resources/5
        // All authenticated users can view a resource
        [HttpGet("{id}")]
        public async Task<ActionResult<Resource>> GetResource(int id)
        {
            var resource = await _context.Resources.FindAsync(id);

            if (resource == null)
                return NotFound("Resource not found.");

            return resource;
        }

        // POST: api/Resources
        // Only Admin and Emergency Coordinator can create resources
        [HttpPost]
        [Authorize(Roles = AppRoles.ResourceManagers)]
        public async Task<ActionResult<Resource>> CreateResource(Resource resource)
        {
            if (string.IsNullOrWhiteSpace(resource.ResourceName))
                return BadRequest("Resource name is required.");

            if (string.IsNullOrWhiteSpace(resource.Category))
                return BadRequest("Resource category is required.");

            if (resource.QuantityAvailable < 0)
                return BadRequest("Quantity cannot be negative.");

            if (string.IsNullOrWhiteSpace(resource.Unit))
                return BadRequest("Resource unit is required.");

            if (string.IsNullOrWhiteSpace(resource.StorageLocation))
                return BadRequest("Storage location is required.");

            resource.Id = 0;
            resource.CreatedAt = DateTime.UtcNow;

            _context.Resources.Add(resource);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetResource),
                new { id = resource.Id },
                resource);
        }

        // PUT: api/Resources/5
        // Only Admin and Emergency Coordinator can update resources
        [HttpPut("{id}")]
        [Authorize(Roles = AppRoles.ResourceManagers)]
        public async Task<IActionResult> UpdateResource(int id, Resource resource)
        {
            if (id != resource.Id)
                return BadRequest("Resource ID mismatch.");

            var existingResource = await _context.Resources.FindAsync(id);

            if (existingResource == null)
                return NotFound("Resource not found.");

            if (string.IsNullOrWhiteSpace(resource.ResourceName))
                return BadRequest("Resource name is required.");

            if (string.IsNullOrWhiteSpace(resource.Category))
                return BadRequest("Resource category is required.");

            if (string.IsNullOrWhiteSpace(resource.Unit))
                return BadRequest("Resource unit is required.");

            if (string.IsNullOrWhiteSpace(resource.StorageLocation))
                return BadRequest("Storage location is required.");

            if (resource.QuantityAvailable < 0)
                return BadRequest("Quantity cannot be negative.");

            existingResource.ResourceName = resource.ResourceName;
            existingResource.Category = resource.Category;
            existingResource.Description = resource.Description;
            existingResource.QuantityAvailable = resource.QuantityAvailable;
            existingResource.Unit = resource.Unit;
            existingResource.StorageLocation = resource.StorageLocation;
            existingResource.Status = resource.Status;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/Resources/5
        // Only Admin can delete resources
        [HttpDelete("{id}")]
        [Authorize(Roles = AppRoles.SystemAdministrators)]
        public async Task<IActionResult> DeleteResource(int id)
        {
            var resource = await _context.Resources.FindAsync(id);

            if (resource == null)
                return NotFound("Resource not found.");

            _context.Resources.Remove(resource);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
