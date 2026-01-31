using MediatR;
using XbrlProcessor.Application.Validation.FindDuplicateContexts;

namespace XbrlProcessor.Console.ExecutionUnits;

public sealed class ValidationExecutionUnit : IExecutionUnit
{
    private readonly IMediator _mediator;
    private readonly string _filePath;

    public ValidationExecutionUnit(IMediator mediator, string filePath)
    {
        _mediator = mediator;
        _filePath = filePath;
    }

    public string Name => "Finding duplicate contexts";
    public int Priority => 1;

    public async Task ExecuteAsync()
    {
        System.Console.WriteLine($"{Priority}. {Name} in report1.xbrl...\n");

        var query = new FindDuplicateContextsQuery(_filePath);
        var result = await _mediator.Send(query);

        if (!result.IsSuccess)
        {
            System.Console.WriteLine($"Error: {result.Error}");
            return;
        }

        var duplicates = result.Value!;

        if (duplicates.DuplicateGroups.Count == 0)
        {
            System.Console.WriteLine("No duplicate contexts found.");
        }
        else
        {
            System.Console.WriteLine($"Found {duplicates.DuplicateGroups.Count} groups of duplicate contexts:");
            System.Console.WriteLine($"Total duplicates: {duplicates.TotalDuplicates}\n");

            foreach (var group in duplicates.DuplicateGroups)
            {
                System.Console.WriteLine($"Duplicate group ({group.ContextIds.Count} contexts):");
                System.Console.WriteLine($"  IDs: {string.Join(", ", group.ContextIds)}");
                System.Console.WriteLine($"  Entity: {group.EntityValue} ({group.EntityScheme})");
                System.Console.WriteLine($"  Period: {group.PeriodDescription}");
                System.Console.WriteLine($"  Scenarios: {group.ScenariosDescription}");
                System.Console.WriteLine();
            }
        }
    }
}
