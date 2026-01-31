using MediatR;
using XbrlProcessor.Application.Abstractions;
using XbrlProcessor.Application.Merging.MergeInstances;

namespace XbrlProcessor.Console.ExecutionUnits;

public sealed class MergingExecutionUnit : IExecutionUnit
{
    private readonly IMediator _mediator;
    private readonly IXbrlParser _parser;
    private readonly string _file1;
    private readonly string _file2;
    private readonly string _outputPath;

    public MergingExecutionUnit(
        IMediator mediator,
        IXbrlParser parser,
        string file1,
        string file2,
        string outputPath)
    {
        _mediator = mediator;
        _parser = parser;
        _file1 = file1;
        _file2 = file2;
        _outputPath = outputPath;
    }

    public string Name => "Merging reports";
    public int Priority => 2;

    public async Task ExecuteAsync()
    {
        System.Console.WriteLine($"\n{Priority}. {Name} (report1 + report2)...\n");

        var command = new MergeInstancesCommand(_file1, _file2, _outputPath);
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            System.Console.WriteLine($"Error: {result.Error}");
            return;
        }

        System.Console.WriteLine($"Successfully merged reports to: {_outputPath}");

        var report1 = await _parser.ParseAsync(_file1);
        var report2 = await _parser.ParseAsync(_file2);
        var merged = await _parser.ParseAsync(_outputPath);

        if (report1.IsSuccess && report2.IsSuccess && merged.IsSuccess)
        {
            System.Console.WriteLine("\nStatistics:");
            System.Console.WriteLine($"  Report 1: {report1.Value!.Contexts.Count} contexts, {report1.Value.Units.Count} units, {report1.Value.Facts.Count} facts");
            System.Console.WriteLine($"  Report 2: {report2.Value!.Contexts.Count} contexts, {report2.Value.Units.Count} units, {report2.Value.Facts.Count} facts");
            System.Console.WriteLine($"  Merged:   {merged.Value!.Contexts.Count} contexts, {merged.Value.Units.Count} units, {merged.Value.Facts.Count} facts");
        }

        System.Console.WriteLine();
    }
}
