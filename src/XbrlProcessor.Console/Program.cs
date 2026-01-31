using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using XbrlProcessor.Application;
using XbrlProcessor.Application.Abstractions;
using XbrlProcessor.Console;
using XbrlProcessor.Console.ExecutionUnits;
using XbrlProcessor.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure();

var host = builder.Build();

var basePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources");
var report1Path = Path.Combine(basePath, "report1.xbrl");
var report2Path = Path.Combine(basePath, "report2.xbrl");
var mergedPath = Path.Combine(basePath, "merged_report.xbrl");

var mediator = host.Services.GetRequiredService<IMediator>();
var parser = host.Services.GetRequiredService<IXbrlParser>();
var xpathService = host.Services.GetRequiredService<IXPathQueryService>();

var executionUnits = new IExecutionUnit[]
{
    new ValidationExecutionUnit(mediator, report1Path),
    new MergingExecutionUnit(mediator, parser, report1Path, report2Path, mergedPath),
    new ComparisonExecutionUnit(mediator, report1Path, report2Path),
    new XPathQueryExecutionUnit(xpathService, report1Path)
};

Console.WriteLine("=== XBRL Processor ===\n");

foreach (var unit in executionUnits.OrderBy(u => u.Priority))
{
    await unit.ExecuteAsync();
}

Console.WriteLine("\nCompleted successfully!");
