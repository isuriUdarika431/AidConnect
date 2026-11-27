namespace AidConnect.API.Strategies;

public interface IAllocationPriorityStrategy
{
    string Calculate(string requestedPriority, string disasterSeverity);
}

public interface IAllocationStrategyFactory
{
    IAllocationPriorityStrategy Create(string strategyName = "highest-priority-wins");
}
