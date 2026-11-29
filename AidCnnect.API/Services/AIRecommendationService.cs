using AidConnect.API.Interfaces;
using AidConnect.API.Models;

namespace AidConnect.API.Services;

/// <summary>
/// Transparent, rule-based decision support. It is not a trained ML model;
/// every result is advisory and requires authorised human review.
/// </summary>
public sealed class AIRecommendationService
{
    private readonly IRepository<AidRequest> _requests;
    private readonly IRepository<Disaster> _disasters;

    public AIRecommendationService(
        IRepository<AidRequest> requests,
        IRepository<Disaster> disasters)
    {
        _requests = requests;
        _disasters = disasters;
    }

    public async Task<string> AnalyzeAidRequestAsync(int aidRequestId)
    {
        var result = await AnalyzeAidRequestDetailedAsync(aidRequestId);
        return $"Recommended Priority: {result.RecommendedPriority}. " +
               $"Confidence indicator: {result.ConfidenceScore}%. " +
               result.Explanation;
    }

    public async Task<AIRecommendationAnalysisResult> AnalyzeAidRequestDetailedAsync(int aidRequestId)
    {
        if (aidRequestId <= 0)
            throw new ArgumentException("Invalid aid request ID.");

        var request = await _requests.GetByIdAsync(aidRequestId);
        if (request is null)
            throw new KeyNotFoundException("Aid request not found.");

        var score = 0;
        if (request.PeopleAffected >= 100) score += 4;
        else if (request.PeopleAffected >= 50) score += 3;
        else if (request.PeopleAffected >= 30) score += 2;
        else if (request.PeopleAffected > 0) score += 1;

        var requestPriority = NormalizePriority(request.Priority, "Medium");
        score += PriorityWeight(requestPriority);

        var disasterSeverity = "Medium";
        if (request.DisasterId is int disasterId)
        {
            var disaster = await _disasters.GetByIdAsync(disasterId);
            if (disaster is not null)
            {
                disasterSeverity = NormalizePriority(disaster.Severity, "Medium");
            }
        }
        score += PriorityWeight(disasterSeverity);

        var recommendedPriority = score >= 10 ? "Critical"
            : score >= 8 ? "High"
            : score >= 5 ? "Medium" : "Low";

        // A deterministic confidence indicator based on the amount of rule evidence,
        // not a statistical probability from a trained model.
        var confidenceScore = Math.Min(95, 70 + score * 2);
        var explanation =
            $"The rule-based assessment considered {request.PeopleAffected} people affected, " +
            $"the request priority ({requestPriority}), and disaster severity ({disasterSeverity}). " +
            $"It recommends {recommendedPriority}. This score is an indicative confidence measure, " +
            "not a model-calibrated probability. An authorised officer must approve or override it.";

        return new AIRecommendationAnalysisResult
        {
            AidRequestId = request.Id,
            PeopleAffected = request.PeopleAffected,
            ExistingPriority = requestPriority,
            DisasterSeverity = disasterSeverity,
            RecommendedPriority = recommendedPriority,
            ConfidenceScore = confidenceScore,
            Explanation = explanation
        };
    }

    /// <summary>
    /// Finds possible duplicate requests. Candidates are reported for human review;
    /// this method never merges or deletes any request.
    /// </summary>
    public async Task<IReadOnlyList<PotentialDuplicateResult>> DetectPotentialDuplicatesAsync(int aidRequestId)
    {
        if (aidRequestId <= 0)
            throw new ArgumentException("Invalid aid request ID.");

        var all = await _requests.GetAllAsync();
        var request = all.FirstOrDefault(x => x.Id == aidRequestId);
        if (request is null)
            throw new KeyNotFoundException("Aid request not found.");

        var results = all
            .Where(candidate => candidate.Id != request.Id)
            .Where(candidate => candidate.Status is not "Rejected" and not "Cancelled")
            .Select(candidate => new PotentialDuplicateResult
            {
                AidRequestId = candidate.Id,
                RequestTitle = candidate.RequestTitle,
                RequestType = candidate.RequestType,
                Location = candidate.Location,
                Status = candidate.Status,
                SimilarityScore = CalculateSimilarity(request, candidate),
                CreatedAt = candidate.CreatedAt
            })
            .Where(candidate => candidate.SimilarityScore >= 55)
            .OrderByDescending(candidate => candidate.SimilarityScore)
            .Take(10)
            .ToList();

        return results;
    }

    private static int CalculateSimilarity(AidRequest left, AidRequest right)
    {
        var score = 0d;
        if (string.Equals(left.RequestType.Trim(), right.RequestType.Trim(), StringComparison.OrdinalIgnoreCase))
            score += 30;

        if (string.Equals(left.Location.Trim(), right.Location.Trim(), StringComparison.OrdinalIgnoreCase))
            score += 25;

        if (HasCoordinates(left) && HasCoordinates(right) && DistanceKm(left, right) <= 2.0)
            score += 25;

        score += TokenSimilarity(left.RequestTitle, right.RequestTitle) * 20;
        return (int)Math.Round(Math.Min(100, score));
    }

    private static double TokenSimilarity(string? a, string? b)
    {
        var left = Tokens(a);
        var right = Tokens(b);
        if (left.Count == 0 || right.Count == 0) return 0;
        var overlap = left.Intersect(right).Count();
        var union = left.Union(right).Count();
        return union == 0 ? 0 : (double)overlap / union;
    }

    private static HashSet<string> Tokens(string? value) =>
        (value ?? string.Empty)
            .ToLowerInvariant()
            .Split(new[] { ' ', ',', '.', '-', '/', '\\', ':', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(token => token.Length > 2)
            .ToHashSet();

    private static bool HasCoordinates(AidRequest request) =>
        request.Latitude is >= -90 and <= 90 &&
        request.Longitude is >= -180 and <= 180 &&
        (request.Latitude != 0 || request.Longitude != 0);

    private static double DistanceKm(AidRequest a, AidRequest b)
    {
        const double earthRadius = 6371;
        var dLat = DegreesToRadians(b.Latitude - a.Latitude);
        var dLon = DegreesToRadians(b.Longitude - a.Longitude);
        var lat1 = DegreesToRadians(a.Latitude);
        var lat2 = DegreesToRadians(b.Latitude);
        var haversine = Math.Pow(Math.Sin(dLat / 2), 2) +
                        Math.Cos(lat1) * Math.Cos(lat2) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 2 * earthRadius * Math.Asin(Math.Min(1, Math.Sqrt(haversine)));
    }

    private static double DegreesToRadians(double value) => value * Math.PI / 180;

    private static int PriorityWeight(string value) => value switch
    {
        "Critical" => 4,
        "High" => 3,
        "Medium" => 2,
        "Low" => 1,
        _ => 2
    };

    private static string NormalizePriority(string? value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        return value.Trim().ToLowerInvariant() switch
        {
            "low" => "Low",
            "medium" => "Medium",
            "high" => "High",
            "critical" => "Critical",
            _ => fallback
        };
    }
}

public sealed class AIRecommendationAnalysisResult
{
    public int AidRequestId { get; set; }
    public int PeopleAffected { get; set; }
    public string ExistingPriority { get; set; } = string.Empty;
    public string DisasterSeverity { get; set; } = string.Empty;
    public string RecommendedPriority { get; set; } = string.Empty;
    public int ConfidenceScore { get; set; }
    public string Explanation { get; set; } = string.Empty;
}

public sealed class PotentialDuplicateResult
{
    public int AidRequestId { get; set; }
    public string RequestTitle { get; set; } = string.Empty;
    public string RequestType { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int SimilarityScore { get; set; }
    public DateTime CreatedAt { get; set; }
}
