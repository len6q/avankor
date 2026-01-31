using MediatR;
using XbrlProcessor.Application.Comparison.CompareInstances;

namespace XbrlProcessor.Console.ExecutionUnits;

public sealed class ComparisonExecutionUnit : IExecutionUnit
{
    private readonly IMediator _mediator;
    private readonly string _file1;
    private readonly string _file2;

    public ComparisonExecutionUnit(IMediator mediator, string file1, string file2)
    {
        _mediator = mediator;
        _file1 = file1;
        _file2 = file2;
    }

    public string Name => "Comparing reports";
    public int Priority => 3;

    public async Task ExecuteAsync()
    {
        System.Console.WriteLine($"\n{Priority}. {Name} (report1 vs report2)...\n");

        var query = new CompareInstancesQuery(_file1, _file2);
        var result = await _mediator.Send(query);

        if (!result.IsSuccess)
        {
            System.Console.WriteLine($"Error: {result.Error}");
            return;
        }

        var comparison = result.Value!;

        System.Console.WriteLine($"Missing facts (in report1 but not in report2): {comparison.MissingFacts.Count}");
        if (comparison.MissingFacts.Count > 0)
        {
            foreach (var fact in comparison.MissingFacts.Take(3))
            {
                System.Console.WriteLine($"  - {fact.ElementName}: {fact.Value}");
                System.Console.WriteLine($"    {fact.ContextDescription}");
            }
            if (comparison.MissingFacts.Count > 3)
            {
                System.Console.WriteLine($"    ... and {comparison.MissingFacts.Count - 3} more");
            }
        }

        System.Console.WriteLine($"\nNew facts (in report2 but not in report1): {comparison.NewFacts.Count}");
        if (comparison.NewFacts.Count > 0)
        {
            foreach (var fact in comparison.NewFacts.Take(3))
            {
                System.Console.WriteLine($"  - {fact.ElementName}: {fact.Value}");
                System.Console.WriteLine($"    {fact.ContextDescription}");
            }
            if (comparison.NewFacts.Count > 3)
            {
                System.Console.WriteLine($"    ... and {comparison.NewFacts.Count - 3} more");
            }
        }

        System.Console.WriteLine($"\nChanged facts (different values): {comparison.ChangedFacts.Count}");
        if (comparison.ChangedFacts.Count > 0)
        {
            foreach (var fact in comparison.ChangedFacts.Take(3))
            {
                System.Console.WriteLine($"  - {fact.ElementName}:");
                System.Console.WriteLine($"    Old: {fact.OldValue} -> New: {fact.NewValue}");
                System.Console.WriteLine($"    {fact.ContextDescription}");
            }
            if (comparison.ChangedFacts.Count > 3)
            {
                System.Console.WriteLine($"    ... and {comparison.ChangedFacts.Count - 3} more");
            }
        }

        System.Console.WriteLine();
    }
}
