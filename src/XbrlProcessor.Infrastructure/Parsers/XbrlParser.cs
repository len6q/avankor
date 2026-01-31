using System.Xml.Linq;
using XbrlProcessor.Application.Abstractions;
using XbrlProcessor.Application.Common;
using XbrlProcessor.Domain;

namespace XbrlProcessor.Infrastructure.Parsers;

public sealed class XbrlParser : IXbrlParser
{
    private static readonly XNamespace NsXbrli = "http://www.xbrl.org/2003/instance";
    private static readonly XNamespace NsXbrldi = "http://xbrl.org/2006/xbrldi";
    private static readonly XNamespace NsDimInt = "http://www.cbr.ru/xbrl/udr/dim/dim-int";

    public async Task<Result<Instance>> ParseAsync(string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(filePath))
                return Result<Instance>.Failure($"File not found: {filePath}");

            var content = await File.ReadAllTextAsync(filePath, cancellationToken);
            return ParseXml(content);
        }
        catch (Exception ex)
        {
            return Result<Instance>.Failure($"Error reading file: {ex.Message}");
        }
    }

    public Result<Instance> ParseXml(string xmlContent)
    {
        try
        {
            var doc = XDocument.Parse(xmlContent);
            var root = doc.Root ?? throw new InvalidOperationException("XML root is null");

            var instance = new Instance
            {
                Contexts = ParseContexts(root),
                Units = ParseUnits(root),
                Facts = ParseFacts(root)
            };

            return Result<Instance>.Success(instance);
        }
        catch (Exception ex)
        {
            return Result<Instance>.Failure($"Error parsing XML: {ex.Message}");
        }
    }

    private static Contexts ParseContexts(XElement root)
    {
        var contexts = new Contexts();
        var contextElements = root.Elements(NsXbrli + "context");

        foreach (var element in contextElements)
        {
            var context = ParseContext(element);
            contexts.Add(context);
        }

        return contexts;
    }

    private static Context ParseContext(XElement element)
    {
        var id = element.Attribute("id")?.Value
            ?? throw new InvalidOperationException("Context missing id attribute");

        var entity = element.Element(NsXbrli + "entity")
            ?? throw new InvalidOperationException("Context missing entity element");

        var identifier = entity.Element(NsXbrli + "identifier")
            ?? throw new InvalidOperationException("Entity missing identifier element");

        var period = element.Element(NsXbrli + "period")
            ?? throw new InvalidOperationException("Context missing period element");

        var scenario = element.Element(NsXbrli + "scenario");

        return new Context
        {
            Id = id,
            EntityValue = identifier.Value,
            EntityScheme = identifier.Attribute("scheme")?.Value ?? string.Empty,
            EntitySegment = entity.Element(NsXbrli + "segment")?.Value,
            PeriodInstant = ParseDateTime(period.Element(NsXbrli + "instant")?.Value),
            PeriodStartDate = ParseDateTime(period.Element(NsXbrli + "startDate")?.Value),
            PeriodEndDate = ParseDateTime(period.Element(NsXbrli + "endDate")?.Value),
            PeriodForever = period.Element(NsXbrli + "forever") is not null,
            Scenarios = scenario is not null ? ParseScenarios(scenario) : new Scenarios()
        };
    }

    private static Scenarios ParseScenarios(XElement scenarioElement)
    {
        var scenarios = new Scenarios();

        foreach (var member in scenarioElement.Elements())
        {
            var dimensionAttr = member.Attribute("dimension")?.Value;
            if (dimensionAttr is null) continue;

            var scenario = member.Name.LocalName switch
            {
                "typedMember" => ParseTypedMember(member, dimensionAttr),
                "explicitMember" => ParseExplicitMember(member, dimensionAttr),
                _ => null
            };

            if (scenario is not null)
                scenarios.Add(scenario);
        }

        return scenarios;
    }

    private static Scenario ParseTypedMember(XElement member, string dimensionAttr)
    {
        var child = member.Elements().FirstOrDefault();

        return new Scenario
        {
            DimensionType = "typedMember",
            DimensionName = dimensionAttr,
            DimensionCode = child?.Name.LocalName,
            DimensionValue = child?.Value ?? string.Empty
        };
    }

    private static Scenario ParseExplicitMember(XElement member, string dimensionAttr)
    {
        return new Scenario
        {
            DimensionType = "explicitMember",
            DimensionName = dimensionAttr,
            DimensionValue = member.Value
        };
    }

    private static Units ParseUnits(XElement root)
    {
        var units = new Units();
        var unitElements = root.Elements(NsXbrli + "unit");

        foreach (var element in unitElements)
        {
            var unit = ParseUnit(element);
            units.Add(unit);
        }

        return units;
    }

    private static Unit ParseUnit(XElement element)
    {
        var id = element.Attribute("id")?.Value
            ?? throw new InvalidOperationException("Unit missing id attribute");

        var measure = element.Element(NsXbrli + "measure")?.Value ?? string.Empty;
        var divide = element.Element(NsXbrli + "divide");

        string? numerator = null;
        string? denominator = null;

        if (divide is not null)
        {
            numerator = divide.Element(NsXbrli + "unitNumerator")
                ?.Element(NsXbrli + "measure")?.Value;
            denominator = divide.Element(NsXbrli + "unitDenominator")
                ?.Element(NsXbrli + "measure")?.Value;
        }

        return new Unit
        {
            Id = id,
            Measure = measure,
            Numerator = numerator,
            Denominator = denominator
        };
    }

    private static Facts ParseFacts(XElement root)
    {
        var facts = new Facts();

        var factElements = root.Elements()
            .Where(e => e.Name.Namespace != NsXbrli
                && e.Name.LocalName != "schemaRef"
                && e.Attribute("contextRef") is not null);

        foreach (var element in factElements)
        {
            var fact = ParseFact(element);
            facts.Add(fact);
        }

        return facts;
    }

    private static Fact ParseFact(XElement element)
    {
        var id = element.Attribute("id")?.Value
            ?? throw new InvalidOperationException("Fact missing id attribute");

        var contextRef = element.Attribute("contextRef")?.Value
            ?? throw new InvalidOperationException("Fact missing contextRef attribute");

        return new Fact
        {
            Id = id,
            ElementName = element.Name.LocalName,
            ContextRef = contextRef,
            UnitRef = element.Attribute("unitRef")?.Value,
            Decimals = ParseInt(element.Attribute("decimals")?.Value),
            Precision = ParseInt(element.Attribute("precision")?.Value),
            Value = element.Value
        };
    }

    private static DateTime? ParseDateTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return DateTime.TryParse(value, out var result) ? result : null;
    }

    private static int? ParseInt(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return int.TryParse(value, out var result) ? result : null;
    }
}
