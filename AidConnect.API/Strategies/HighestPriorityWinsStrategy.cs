namespace AidConnect.API.Strategies;

/// <summary>
/// Strategy that uses whichever priority is more urgent: the request or its disaster.
/// </summary>
public sealed class HighestPriorityWinsStrategy : IAllocationPriorityStrategy
{
    private static readonly IReadOnlyDictionary<string, int> Levels =
        new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Low"] = 1,
            ["Medium"] = 2,
            ["High"] = 3,
            ["Critical"] = 4
        };

    public string Calculate(string requestedPriority, string disasterSeverity)
    {
        if (string.IsNullOrWhiteSpace(requestedPriority) ||
            !Levels.TryGetValue(requestedPriority.Trim(), out var requestLevel))
            throw new ArgumentException("Priority must be Low, Medium, High, or Critical.");

        if (string.IsNullOrWhiteSpace(disasterSeverity) ||
            !Levels.TryGetValue(disasterSeverity.Trim(), out var severityLevel))
            throw new ArgumentException("Disaster severity must be Low, Medium, High, or Critical.");

        return severityLevel > requestLevel
            ? Normalize(disasterSeverity)
            : Normalize(requestedPriority);
    }

    private static string Normalize(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "low" => "Low",
            "medium" => "Medium",
            "high" => "High",
            "critical" => "Critical",
            _ => value.Trim()
        };
}
