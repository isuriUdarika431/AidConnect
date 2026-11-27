namespace AidConnect.API.Strategies;

/// <summary>Factory for selecting an allocation-priority strategy.</summary>
public sealed class AllocationStrategyFactory : IAllocationStrategyFactory
{
    private readonly IServiceProvider _services;

    public AllocationStrategyFactory(IServiceProvider services) => _services = services;

    public IAllocationPriorityStrategy Create(string strategyName = "highest-priority-wins")
    {
        return strategyName.Trim().ToLowerInvariant() switch
        {
            "highest-priority-wins" => _services.GetRequiredService<HighestPriorityWinsStrategy>(),
            _ => throw new ArgumentOutOfRangeException(nameof(strategyName), strategyName, "Unknown allocation strategy.")
        };
    }
}
