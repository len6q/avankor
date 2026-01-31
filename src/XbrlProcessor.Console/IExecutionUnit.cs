namespace XbrlProcessor.Console;

public interface IExecutionUnit
{
    string Name { get; }
    int Priority { get; }
    Task ExecuteAsync();
}
