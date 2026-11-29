using AidConnect.API.Security;

using AidConnect.API.Data;
using AidConnect.API.Models;
using AidConnect.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AidConnect.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = AppRoles.CrisisManagers)]
    public class AIRecommendationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly AIRecommendationService _aiRecommendationService;

        private static readonly string[] AllowedPriorities =
        {
            "Low", "Medium", "High", "Critical"
        };

        public AIRecommendationsController(
            ApplicationDbContext context,
            AIRecommendationService aiRecommendationService)
        {
            _context = context;
            _aiRecommendationService = aiRecommendationService;
        }

        // GET: api/AIRecommendations
        [HttpGet]
        public async Task<ActionResult<IEnumerable<AIRecommendation>>> GetRecommendations()
        {
            return await _context.AIRecommendations
                .AsNoTracking()
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        // GET: api/AIRecommendations/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<AIRecommendation>> GetRecommendation(int id)
        {
            var recommendation = await _context.AIRecommendations
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (recommendation == null)
                return NotFound("AI recommendation not found.");

            return Ok(recommendation);
        }

        // GET: api/AIRecommendations/pending
        [HttpGet("pending")]
        public async Task<ActionResult<IEnumerable<AIRecommendation>>> GetPendingRecommendations()
        {
            return await _context.AIRecommendations
                .AsNoTracking()
                .Where(r => r.HumanDecision == "Pending")
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        // GET: api/AIRecommendations/duplicates/5
        // Possible duplicates are surfaced for human review; no request is deleted or merged.
        [HttpGet("duplicates/{aidRequestId:int}")]
        public async Task<IActionResult> GetPotentialDuplicates(int aidRequestId)
        {
            try
            {
                var matches = await _aiRecommendationService.DetectPotentialDuplicatesAsync(aidRequestId);
                return Ok(new { aidRequestId, candidates = matches, humanReviewRequired = true });
            }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        }

        // GET: api/AIRecommendations/demand-forecast
        // A simple trend projection from the previous two 30-day windows.
        [HttpGet("demand-forecast")]
        public async Task<IActionResult> GetDemandForecast(CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var recentStart = now.AddDays(-30);
            var previousStart = now.AddDays(-60);
            var usage = await _context.AidRequestItems.AsNoTracking()
                .Where(i => i.AidRequest != null && i.Resource != null &&
                    i.AidRequest.CreatedAt >= previousStart && i.AidRequest.CreatedAt < now)
                .Select(i => new
                {
                    i.ResourceId,
                    ResourceName = i.Resource!.ResourceName,
                    Category = i.Resource.Category,
                    i.QuantityRequired,
                    RequestCreatedAt = i.AidRequest!.CreatedAt
                })
                .ToListAsync(cancellationToken);

            var forecasts = usage.GroupBy(x => new { x.ResourceId, x.ResourceName, x.Category })
                .Select(group =>
                {
                    var recent = group.Where(x => x.RequestCreatedAt >= recentStart).Sum(x => x.QuantityRequired);
                    var previous = group.Where(x => x.RequestCreatedAt < recentStart).Sum(x => x.QuantityRequired);
                    return new
                    {
                        group.Key.ResourceId, group.Key.ResourceName, group.Key.Category,
                        demandLast30Days = recent,
                        demandPrevious30Days = previous,
                        projectedNext30Days = Math.Max(0, recent + Math.Max(0, recent - previous)),
                        method = "Rule-based 30-day trend extrapolation"
                    };
                })
                .OrderByDescending(x => x.projectedNext30Days)
                .ToList();

            return Ok(new { generatedAt = now, forecasts });
        }

        // GET: api/AIRecommendations/review-flags
        // Flags unusual records for staff review; this endpoint never changes request status.
        [HttpGet("review-flags")]
        public async Task<IActionResult> GetAnomalyReviewFlags(CancellationToken cancellationToken)
        {
            var active = await _context.AidRequests.AsNoTracking()
                .Where(r => r.Status != "Rejected" && r.Status != "Completed")
                .OrderByDescending(r => r.CreatedAt)
                .Take(1000)
                .ToListAsync(cancellationToken);

            var flags = new List<object>();
            foreach (var request in active)
            {
                var reasons = new List<string>();
                if (request.PeopleAffected > 1000)
                    reasons.Add("Reported number of people affected is above the review threshold (1,000).");

                var repeated = active.Count(other => other.Id != request.Id &&
                    other.UserId == request.UserId &&
                    other.RequestType.Equals(request.RequestType, StringComparison.OrdinalIgnoreCase) &&
                    other.Location.Equals(request.Location, StringComparison.OrdinalIgnoreCase) &&
                    Math.Abs((other.CreatedAt - request.CreatedAt).TotalHours) <= 24);
                if (repeated > 0)
                    reasons.Add("A similar request from the same account and location was recorded within 24 hours.");

                if (reasons.Count > 0)
                    flags.Add(new { request.Id, request.RequestTitle, request.Location, request.Priority, request.Status, reasons });
            }

            return Ok(new { generatedAt = DateTime.UtcNow, reviewRequired = true, flags });
        }

        // GET: api/AIRecommendations/aid-request/5
        [HttpGet("aid-request/{aidRequestId:int}")]
        public async Task<ActionResult<IEnumerable<AIRecommendation>>> GetRecommendationsByAidRequest(
            int aidRequestId)
        {
            var exists = await _context.AidRequests
                .AnyAsync(r => r.Id == aidRequestId);

            if (!exists)
                return NotFound("Aid request not found.");

            return await _context.AIRecommendations
                .AsNoTracking()
                .Where(r => r.AidRequestId == aidRequestId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        // GET: api/AIRecommendations/5/audit
        [HttpGet("{id:int}/audit")]
        public async Task<IActionResult> GetAuditDetails(int id)
        {
            var recommendation = await _context.AIRecommendations
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (recommendation == null)
                return NotFound("AI recommendation not found.");

            return Ok(new
            {
                recommendation.Id,
                recommendation.AidRequestId,
                recommendation.RecommendationType,
                recommendation.Description,
                recommendation.ConfidenceScore,
                recommendation.RecommendedPriority,
                recommendation.HumanOverridePriority,
                recommendation.FinalPriority,
                recommendation.HumanDecision,
                recommendation.ReviewedBy,
                recommendation.CreatedAt,
                recommendation.ReviewedAt,
                recommendation.ReviewNotes
            });
        }

        // POST: api/AIRecommendations/analyze/5
        [HttpPost("analyze/{aidRequestId:int}")]
        public async Task<IActionResult> AnalyzeAidRequest(int aidRequestId)
        {
            try
            {
                var result = await _aiRecommendationService
                    .AnalyzeAidRequestDetailedAsync(aidRequestId);

                var recommendation = new AIRecommendation
                {
                    AidRequestId = result.AidRequestId,
                    RecommendationType = "Aid Request Priority",
                    Description = result.Explanation,
                    RecommendedAction =
                        $"Review and consider assigning {result.RecommendedPriority} priority.",
                    ConfidenceScore = result.ConfidenceScore / 100.0,
                    RecommendedPriority = result.RecommendedPriority,
                    HumanOverridePriority = string.Empty,
                    FinalPriority = string.Empty,
                    HumanDecision = "Pending",
                    ReviewedBy = string.Empty,
                    CreatedAt = DateTime.UtcNow,
                    ReviewedAt = null,
                    ReviewNotes = string.Empty
                };

                _context.AIRecommendations.Add(recommendation);
                await _context.SaveChangesAsync();

                return CreatedAtAction(
                    nameof(GetRecommendation),
                    new { id = recommendation.Id },
                    new
                    {
                        recommendation,
                        analysis = result,
                        message = "Recommendation generated. Human review is required."
                    });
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

        // POST: api/AIRecommendations
        [HttpPost]
        public async Task<ActionResult<AIRecommendation>> CreateRecommendation(
            [FromBody] AIRecommendation recommendation)
        {
            if (recommendation == null)
                return BadRequest("Recommendation details are required.");

            if (string.IsNullOrWhiteSpace(recommendation.RecommendationType) ||
                string.IsNullOrWhiteSpace(recommendation.Description) ||
                string.IsNullOrWhiteSpace(recommendation.RecommendedAction))
            {
                return BadRequest("Recommendation details are required.");
            }

            if (recommendation.ConfidenceScore < 0 ||
                recommendation.ConfidenceScore > 1)
            {
                return BadRequest("Confidence score must be between 0 and 1.");
            }

            if (recommendation.AidRequestId.HasValue)
            {
                var exists = await _context.AidRequests
                    .AnyAsync(r => r.Id == recommendation.AidRequestId.Value);

                if (!exists)
                    return BadRequest("Invalid aid request ID.");
            }

            recommendation.Id = 0;
            recommendation.CreatedAt = DateTime.UtcNow;
            recommendation.HumanDecision = "Pending";
            recommendation.ReviewedBy = string.Empty;
            recommendation.ReviewedAt = null;
            recommendation.ReviewNotes = string.Empty;
            recommendation.HumanOverridePriority = string.Empty;
            recommendation.FinalPriority = string.Empty;

            if (!string.IsNullOrWhiteSpace(recommendation.RecommendedPriority) &&
                !AllowedPriorities.Contains(
                    recommendation.RecommendedPriority,
                    StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest("Invalid recommended priority.");
            }

            _context.AIRecommendations.Add(recommendation);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetRecommendation),
                new { id = recommendation.Id },
                recommendation);
        }

        // PUT: api/AIRecommendations/5/review
        [HttpPut("{id:int}/review")]
        public async Task<IActionResult> ReviewRecommendation(
            int id,
            [FromBody] RecommendationReviewRequest request)
        {
            if (request == null)
                return BadRequest("Review details are required.");

            var recommendation = await _context.AIRecommendations
                .FirstOrDefaultAsync(r => r.Id == id);

            if (recommendation == null)
                return NotFound("AI recommendation not found.");

            if (recommendation.HumanDecision != "Pending")
                return BadRequest("This recommendation has already been reviewed.");

            var decision = request.Decision?.Trim();

            if (decision == null ||
                (!decision.Equals("Approved", StringComparison.OrdinalIgnoreCase) &&
                 !decision.Equals("Rejected", StringComparison.OrdinalIgnoreCase)))
            {
                return BadRequest("Decision must be Approved or Rejected.");
            }

            string? overridePriority = request.OverridePriority?.Trim();

            if (!string.IsNullOrWhiteSpace(overridePriority) &&
                !AllowedPriorities.Contains(
                    overridePriority,
                    StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest(
                    "Override priority must be Low, Medium, High, or Critical.");
            }

            if (decision.Equals("Approved", StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(recommendation.RecommendedPriority) &&
                string.IsNullOrWhiteSpace(overridePriority))
            {
                return BadRequest(
                    "A final priority is required to approve this recommendation.");
            }

            var reviewerName =
                User.FindFirst(ClaimTypes.Name)?.Value ??
                User.FindFirst("name")?.Value;

            if (string.IsNullOrWhiteSpace(reviewerName))
                return Unauthorized("Reviewer identity could not be determined.");

            recommendation.HumanDecision =
                decision.Equals("Approved", StringComparison.OrdinalIgnoreCase)
                    ? "Approved"
                    : "Rejected";

            recommendation.ReviewedBy = reviewerName;
            recommendation.ReviewedAt = DateTime.UtcNow;
            recommendation.ReviewNotes = request.Notes?.Trim() ?? string.Empty;

            if (recommendation.HumanDecision == "Approved")
            {
                if (!string.IsNullOrWhiteSpace(overridePriority))
                {
                    string selectedPriority = AllowedPriorities.First(
                        p => p.Equals(
                            overridePriority,
                            StringComparison.OrdinalIgnoreCase));

                    recommendation.HumanOverridePriority = selectedPriority;
                    recommendation.FinalPriority = selectedPriority;
                }
                else
                {
                    recommendation.HumanOverridePriority = string.Empty;
                    recommendation.FinalPriority =
                        recommendation.RecommendedPriority;
                }
            }
            else
            {
                recommendation.HumanOverridePriority = string.Empty;
                recommendation.FinalPriority = string.Empty;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                recommendation,
                message = "Human review and audit details saved successfully."
            });
        }
    }

    public class RecommendationReviewRequest
    {
        public string Decision { get; set; } = string.Empty;

        public string Notes { get; set; } = string.Empty;

        public string? OverridePriority { get; set; }
    }
}
