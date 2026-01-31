using FluentAssertions;
using XbrlProcessor.Infrastructure.Parsers;

namespace XbrlProcessor.Tests.Infrastructure;

public sealed class XbrlParserTests
{
    private readonly XbrlParser _parser = new();

    [Fact]
    public void Parse_WithValidXml_ShouldReturnSuccess()
    {
        var xml = CreateMinimalXbrl();

        var result = _parser.ParseXml(xml);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
    }

    [Fact]
    public void Parse_WithInvalidXml_ShouldReturnFailure()
    {
        var invalidXml = "not xml content";

        var result = _parser.ParseXml(invalidXml);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("parsing XML");
    }

    [Fact]
    public void Parse_WithContextInstant_ShouldParseCorrectly()
    {
        var xml = CreateXbrlWithInstantContext();

        var result = _parser.ParseXml(xml);

        result.IsSuccess.Should().BeTrue();
        var instance = result.Value!;
        instance.Contexts.Should().HaveCount(1);

        var context = instance.Contexts[0];
        context.Id.Should().Be("C1");
        context.EntityValue.Should().Be("123456789");
        context.EntityScheme.Should().Be("http://test.com");
        context.PeriodInstant.Should().Be(new DateTime(2019, 4, 30));
        context.PeriodStartDate.Should().BeNull();
        context.PeriodEndDate.Should().BeNull();
        context.PeriodForever.Should().BeFalse();
    }

    [Fact]
    public void Parse_WithContextPeriod_ShouldParseCorrectly()
    {
        var xml = CreateXbrlWithPeriodContext();

        var result = _parser.ParseXml(xml);

        result.IsSuccess.Should().BeTrue();
        var context = result.Value!.Contexts[0];
        context.PeriodStartDate.Should().Be(new DateTime(2019, 4, 1));
        context.PeriodEndDate.Should().Be(new DateTime(2019, 4, 30));
        context.PeriodInstant.Should().BeNull();
    }

    [Fact]
    public void Parse_WithContextForever_ShouldParseCorrectly()
    {
        var xml = CreateXbrlWithForeverContext();

        var result = _parser.ParseXml(xml);

        result.IsSuccess.Should().BeTrue();
        var context = result.Value!.Contexts[0];
        context.PeriodForever.Should().BeTrue();
        context.PeriodInstant.Should().BeNull();
        context.PeriodStartDate.Should().BeNull();
        context.PeriodEndDate.Should().BeNull();
    }

    [Fact]
    public void Parse_WithTypedMemberScenario_ShouldParseCorrectly()
    {
        var xml = CreateXbrlWithTypedMemberScenario();

        var result = _parser.ParseXml(xml);

        result.IsSuccess.Should().BeTrue();
        var context = result.Value!.Contexts[0];
        context.Scenarios.Should().HaveCount(1);

        var scenario = context.Scenarios[0];
        scenario.DimensionType.Should().Be("typedMember");
        scenario.DimensionName.Should().Be("dim:TestAxis");
        scenario.DimensionCode.Should().Be("TestCode");
        scenario.DimensionValue.Should().Be("TestValue");
    }

    [Fact]
    public void Parse_WithExplicitMemberScenario_ShouldParseCorrectly()
    {
        var xml = CreateXbrlWithExplicitMemberScenario();

        var result = _parser.ParseXml(xml);

        result.IsSuccess.Should().BeTrue();
        var context = result.Value!.Contexts[0];
        context.Scenarios.Should().HaveCount(1);

        var scenario = context.Scenarios[0];
        scenario.DimensionType.Should().Be("explicitMember");
        scenario.DimensionName.Should().Be("dim:TestAxis");
        scenario.DimensionValue.Should().Be("mem:TestMember");
    }

    [Fact]
    public void Parse_WithMultipleScenarios_ShouldParseAll()
    {
        var xml = CreateXbrlWithMultipleScenarios();

        var result = _parser.ParseXml(xml);

        result.IsSuccess.Should().BeTrue();
        var context = result.Value!.Contexts[0];
        context.Scenarios.Should().HaveCount(2);
    }

    [Fact]
    public void Parse_WithSimpleUnit_ShouldParseCorrectly()
    {
        var xml = CreateXbrlWithSimpleUnit();

        var result = _parser.ParseXml(xml);

        result.IsSuccess.Should().BeTrue();
        var instance = result.Value!;
        instance.Units.Should().HaveCount(1);

        var unit = instance.Units[0];
        unit.Id.Should().Be("RUB");
        unit.Measure.Should().Be("iso4217:RUB");
        unit.Numerator.Should().BeNull();
        unit.Denominator.Should().BeNull();
    }

    [Fact]
    public void Parse_WithDivideUnit_ShouldParseCorrectly()
    {
        var xml = CreateXbrlWithDivideUnit();

        var result = _parser.ParseXml(xml);

        result.IsSuccess.Should().BeTrue();
        var unit = result.Value!.Units[0];
        unit.Id.Should().Be("PerShare");
        unit.Numerator.Should().Be("iso4217:RUB");
        unit.Denominator.Should().Be("xbrli:shares");
    }

    [Fact]
    public void Parse_WithFact_ShouldParseCorrectly()
    {
        var xml = CreateXbrlWithFact();

        var result = _parser.ParseXml(xml);

        result.IsSuccess.Should().BeTrue();
        var instance = result.Value!;
        instance.Facts.Should().HaveCount(1);

        var fact = instance.Facts[0];
        fact.Id.Should().Be("F1");
        fact.ElementName.Should().Be("TestElement");
        fact.ContextRef.Should().Be("C1");
        fact.UnitRef.Should().Be("RUB");
        fact.Decimals.Should().Be(2);
        fact.Value.Should().Be("1000.50");
    }

    [Fact]
    public void Parse_WithMultipleContextsUnitsAndFacts_ShouldParseAll()
    {
        var xml = CreateCompleteXbrl();

        var result = _parser.ParseXml(xml);

        result.IsSuccess.Should().BeTrue();
        var instance = result.Value!;
        instance.Contexts.Should().HaveCount(2);
        instance.Units.Should().HaveCount(2);
        instance.Facts.Should().HaveCount(3);
    }

    private static string CreateMinimalXbrl() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance">
        </xbrli:xbrl>
        """;

    private static string CreateXbrlWithInstantContext() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance">
          <xbrli:context id="C1">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">123456789</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-04-30</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
        </xbrli:xbrl>
        """;

    private static string CreateXbrlWithPeriodContext() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance">
          <xbrli:context id="C1">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">123456789</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:startDate>2019-04-01</xbrli:startDate>
              <xbrli:endDate>2019-04-30</xbrli:endDate>
            </xbrli:period>
          </xbrli:context>
        </xbrli:xbrl>
        """;

    private static string CreateXbrlWithForeverContext() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance">
          <xbrli:context id="C1">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">123456789</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:forever/>
            </xbrli:period>
          </xbrli:context>
        </xbrli:xbrl>
        """;

    private static string CreateXbrlWithTypedMemberScenario() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance" xmlns:xbrldi="http://xbrl.org/2006/xbrldi" xmlns:dim="http://test.com/dim">
          <xbrli:context id="C1">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">123456789</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-04-30</xbrli:instant>
            </xbrli:period>
            <xbrli:scenario>
              <xbrldi:typedMember dimension="dim:TestAxis">
                <dim:TestCode>TestValue</dim:TestCode>
              </xbrldi:typedMember>
            </xbrli:scenario>
          </xbrli:context>
        </xbrli:xbrl>
        """;

    private static string CreateXbrlWithExplicitMemberScenario() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance" xmlns:xbrldi="http://xbrl.org/2006/xbrldi" xmlns:dim="http://test.com/dim" xmlns:mem="http://test.com/mem">
          <xbrli:context id="C1">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">123456789</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-04-30</xbrli:instant>
            </xbrli:period>
            <xbrli:scenario>
              <xbrldi:explicitMember dimension="dim:TestAxis">mem:TestMember</xbrldi:explicitMember>
            </xbrli:scenario>
          </xbrli:context>
        </xbrli:xbrl>
        """;

    private static string CreateXbrlWithMultipleScenarios() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance" xmlns:xbrldi="http://xbrl.org/2006/xbrldi" xmlns:dim="http://test.com/dim" xmlns:mem="http://test.com/mem">
          <xbrli:context id="C1">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">123456789</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-04-30</xbrli:instant>
            </xbrli:period>
            <xbrli:scenario>
              <xbrldi:typedMember dimension="dim:Axis1">
                <dim:Code1>Value1</dim:Code1>
              </xbrldi:typedMember>
              <xbrldi:explicitMember dimension="dim:Axis2">mem:Member2</xbrldi:explicitMember>
            </xbrli:scenario>
          </xbrli:context>
        </xbrli:xbrl>
        """;

    private static string CreateXbrlWithSimpleUnit() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance" xmlns:iso4217="http://www.xbrl.org/2003/iso4217">
          <xbrli:unit id="RUB">
            <xbrli:measure>iso4217:RUB</xbrli:measure>
          </xbrli:unit>
        </xbrli:xbrl>
        """;

    private static string CreateXbrlWithDivideUnit() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance" xmlns:iso4217="http://www.xbrl.org/2003/iso4217">
          <xbrli:unit id="PerShare">
            <xbrli:divide>
              <xbrli:unitNumerator>
                <xbrli:measure>iso4217:RUB</xbrli:measure>
              </xbrli:unitNumerator>
              <xbrli:unitDenominator>
                <xbrli:measure>xbrli:shares</xbrli:measure>
              </xbrli:unitDenominator>
            </xbrli:divide>
          </xbrli:unit>
        </xbrli:xbrl>
        """;

    private static string CreateXbrlWithFact() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance" xmlns:test="http://test.com">
          <xbrli:context id="C1">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">123456789</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-04-30</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
          <xbrli:unit id="RUB">
            <xbrli:measure>iso4217:RUB</xbrli:measure>
          </xbrli:unit>
          <test:TestElement id="F1" contextRef="C1" unitRef="RUB" decimals="2">1000.50</test:TestElement>
        </xbrli:xbrl>
        """;

    private static string CreateCompleteXbrl() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance" xmlns:test="http://test.com" xmlns:iso4217="http://www.xbrl.org/2003/iso4217">
          <xbrli:context id="C1">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">123456789</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-04-30</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
          <xbrli:context id="C2">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">987654321</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-03-31</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
          <xbrli:unit id="RUB">
            <xbrli:measure>iso4217:RUB</xbrli:measure>
          </xbrli:unit>
          <xbrli:unit id="pure">
            <xbrli:measure>xbrli:pure</xbrli:measure>
          </xbrli:unit>
          <test:Element1 id="F1" contextRef="C1" unitRef="RUB" decimals="2">1000.50</test:Element1>
          <test:Element2 id="F2" contextRef="C2" unitRef="RUB">2000</test:Element2>
          <test:Element3 id="F3" contextRef="C1" unitRef="pure">100</test:Element3>
        </xbrli:xbrl>
        """;
}
