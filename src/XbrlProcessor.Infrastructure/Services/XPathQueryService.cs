using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;
using XbrlProcessor.Application.Abstractions;
using XbrlProcessor.Application.Common;

namespace XbrlProcessor.Infrastructure.Services;

public sealed class XPathQueryService : IXPathQueryService
{
    public Result<IReadOnlyList<string>> ExecuteQuery(string filePath, string xpathExpression)
    {
        try
        {
            if (!File.Exists(filePath))
                return Result<IReadOnlyList<string>>.Failure($"File not found: {filePath}");

            var doc = XDocument.Load(filePath);
            var namespaceManager = CreateNamespaceManager();

            var results = doc.XPathSelectElements(xpathExpression, namespaceManager)
                .Select(e => e.Attribute("id")?.Value ?? e.ToString())
                .ToList();

            return Result<IReadOnlyList<string>>.Success(results);
        }
        catch (Exception ex)
        {
            return Result<IReadOnlyList<string>>.Failure($"XPath query failed: {ex.Message}");
        }
    }

    private static XmlNamespaceManager CreateNamespaceManager()
    {
        var nameTable = new NameTable();
        var manager = new XmlNamespaceManager(nameTable);

        manager.AddNamespace("xbrli", "http://www.xbrl.org/2003/instance");
        manager.AddNamespace("xbrldi", "http://xbrl.org/2006/xbrldi");
        manager.AddNamespace("dim-int", "http://www.cbr.ru/xbrl/udr/dim/dim-int");
        manager.AddNamespace("iso4217", "http://www.xbrl.org/2003/iso4217");
        manager.AddNamespace("link", "http://www.xbrl.org/2003/linkbase");
        manager.AddNamespace("mem-int", "http://www.cbr.ru/xbrl/udr/dom/mem-int");
        manager.AddNamespace("purcb-dic", "http://www.cbr.ru/xbrl/nso/purcb/dic/purcb-dic");

        return manager;
    }
}
