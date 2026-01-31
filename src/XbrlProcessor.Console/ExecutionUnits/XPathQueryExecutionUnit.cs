using XbrlProcessor.Application.Abstractions;

namespace XbrlProcessor.Console.ExecutionUnits;

public sealed class XPathQueryExecutionUnit : IExecutionUnit
{
    private readonly IXPathQueryService _xpathService;
    private readonly string _filePath;

    public XPathQueryExecutionUnit(IXPathQueryService xpathService, string filePath)
    {
        _xpathService = xpathService;
        _filePath = filePath;
    }

    public string Name => "Executing XPath queries";
    public int Priority => 4;

    public Task ExecuteAsync()
    {
        System.Console.WriteLine($"\n{Priority}. {Name}...\n");

        var queries = new Dictionary<string, string>
        {
            ["Contexts with instant = 2019-04-30"] = "//xbrli:context[xbrli:period/xbrli:instant = '2019-04-30']",
            ["Contexts with dimension ID_sobstv_CZBTaxis"] = "//xbrli:context[xbrli:scenario//*[@dimension = 'dim-int:ID_sobstv_CZBTaxis']]",
            ["Contexts without scenario"] = "//xbrli:context[not(xbrli:scenario)]"
        };

        foreach (var (description, xpath) in queries)
        {
            System.Console.WriteLine($"{description}:");
            System.Console.WriteLine($"XPath: {xpath}");

            var result = _xpathService.ExecuteQuery(_filePath, xpath);

            if (result.IsSuccess)
            {
                System.Console.WriteLine($"Found {result.Value!.Count} matches:");
                foreach (var match in result.Value!.Take(5))
                {
                    System.Console.WriteLine($"  - {match}");
                }
                if (result.Value!.Count > 5)
                {
                    System.Console.WriteLine($"  ... and {result.Value!.Count - 5} more");
                }
            }
            else
            {
                System.Console.WriteLine($"Error: {result.Error}");
            }

            System.Console.WriteLine();
        }

        return Task.CompletedTask;
    }
}
