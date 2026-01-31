using FluentAssertions;
using XbrlProcessor.Application.Abstractions;
using XbrlProcessor.Application.Comparison.CompareInstances;
using XbrlProcessor.Infrastructure.Parsers;

namespace XbrlProcessor.Tests.Application;

public sealed class CompareInstancesTests
{
    private readonly IXbrlParser _parser = new XbrlParser();

    [Fact]
    public async Task Handle_WithIdenticalReports_ShouldReturnNoDifferences()
    {
        var xml = CreateSampleReport();
        var file1 = CreateTempFile(xml);
        var file2 = CreateTempFile(xml);

        var handler = new CompareInstancesHandler(_parser);
        var query = new CompareInstancesQuery(file1, file2);

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.MissingFacts.Should().BeEmpty();
        result.Value.NewFacts.Should().BeEmpty();
        result.Value.ChangedFacts.Should().BeEmpty();

        File.Delete(file1);
        File.Delete(file2);
    }

    [Fact]
    public async Task Handle_WithMissingFact_ShouldDetectMissingFact()
    {
        var xml1 = CreateReportWithTwoFacts();
        var xml2 = CreateReportWithOneFact();
        var file1 = CreateTempFile(xml1);
        var file2 = CreateTempFile(xml2);

        var handler = new CompareInstancesHandler(_parser);
        var query = new CompareInstancesQuery(file1, file2);

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.MissingFacts.Should().HaveCount(1);
        result.Value.MissingFacts[0].ElementName.Should().Be("Element2");
        result.Value.MissingFacts[0].Value.Should().Be("2000");
        result.Value.NewFacts.Should().BeEmpty();
        result.Value.ChangedFacts.Should().BeEmpty();

        File.Delete(file1);
        File.Delete(file2);
    }

    [Fact]
    public async Task Handle_WithNewFact_ShouldDetectNewFact()
    {
        var xml1 = CreateReportWithOneFact();
        var xml2 = CreateReportWithTwoFacts();
        var file1 = CreateTempFile(xml1);
        var file2 = CreateTempFile(xml2);

        var handler = new CompareInstancesHandler(_parser);
        var query = new CompareInstancesQuery(file1, file2);

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.NewFacts.Should().HaveCount(1);
        result.Value.NewFacts[0].ElementName.Should().Be("Element2");
        result.Value.NewFacts[0].Value.Should().Be("2000");
        result.Value.MissingFacts.Should().BeEmpty();
        result.Value.ChangedFacts.Should().BeEmpty();

        File.Delete(file1);
        File.Delete(file2);
    }

    [Fact]
    public async Task Handle_WithChangedValue_ShouldDetectChange()
    {
        var xml1 = CreateReportWithValue("1000");
        var xml2 = CreateReportWithValue("2000");
        var file1 = CreateTempFile(xml1);
        var file2 = CreateTempFile(xml2);

        var handler = new CompareInstancesHandler(_parser);
        var query = new CompareInstancesQuery(file1, file2);

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.ChangedFacts.Should().HaveCount(1);
        result.Value.ChangedFacts[0].ElementName.Should().Be("Element1");
        result.Value.ChangedFacts[0].OldValue.Should().Be("1000");
        result.Value.ChangedFacts[0].NewValue.Should().Be("2000");
        result.Value.MissingFacts.Should().BeEmpty();
        result.Value.NewFacts.Should().BeEmpty();

        File.Delete(file1);
        File.Delete(file2);
    }

    [Fact]
    public async Task Handle_WithMultipleDifferences_ShouldDetectAll()
    {
        var xml1 = CreateComplexReport1();
        var xml2 = CreateComplexReport2();
        var file1 = CreateTempFile(xml1);
        var file2 = CreateTempFile(xml2);

        var handler = new CompareInstancesHandler(_parser);
        var query = new CompareInstancesQuery(file1, file2);

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.MissingFacts.Should().HaveCount(1);
        result.Value.NewFacts.Should().HaveCount(1);
        result.Value.ChangedFacts.Should().HaveCount(1);

        File.Delete(file1);
        File.Delete(file2);
    }

    [Fact]
    public async Task Handle_WithDifferentContextsButSameLogicalKey_ShouldCompareCorrectly()
    {
        var xml1 = CreateReportWithContextId("C1");
        var xml2 = CreateReportWithContextId("C2");
        var file1 = CreateTempFile(xml1);
        var file2 = CreateTempFile(xml2);

        var handler = new CompareInstancesHandler(_parser);
        var query = new CompareInstancesQuery(file1, file2);

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.MissingFacts.Should().BeEmpty();
        result.Value.NewFacts.Should().BeEmpty();
        result.Value.ChangedFacts.Should().BeEmpty();

        File.Delete(file1);
        File.Delete(file2);
    }

    [Fact]
    public async Task Handle_WithInvalidFirstFile_ShouldReturnFailure()
    {
        var handler = new CompareInstancesHandler(_parser);
        var query = new CompareInstancesQuery("invalid1.xbrl", "invalid2.xbrl");

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Failed to parse first file");
    }

    private static string CreateTempFile(string content)
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, content);
        return path;
    }

    private static string CreateSampleReport() =>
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
          <xbrli:unit id="RUB">
            <xbrli:measure>iso4217:RUB</xbrli:measure>
          </xbrli:unit>
          <test:Element1 id="F1" contextRef="C1" unitRef="RUB">1000</test:Element1>
        </xbrli:xbrl>
        """;

    private static string CreateReportWithOneFact() =>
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
          <xbrli:unit id="RUB">
            <xbrli:measure>iso4217:RUB</xbrli:measure>
          </xbrli:unit>
          <test:Element1 id="F1" contextRef="C1" unitRef="RUB">1000</test:Element1>
        </xbrli:xbrl>
        """;

    private static string CreateReportWithTwoFacts() =>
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
          <xbrli:unit id="RUB">
            <xbrli:measure>iso4217:RUB</xbrli:measure>
          </xbrli:unit>
          <test:Element1 id="F1" contextRef="C1" unitRef="RUB">1000</test:Element1>
          <test:Element2 id="F2" contextRef="C1" unitRef="RUB">2000</test:Element2>
        </xbrli:xbrl>
        """;

    private static string CreateReportWithValue(string value) =>
        $$"""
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
          <xbrli:unit id="RUB">
            <xbrli:measure>iso4217:RUB</xbrli:measure>
          </xbrli:unit>
          <test:Element1 id="F1" contextRef="C1" unitRef="RUB">{{value}}</test:Element1>
        </xbrli:xbrl>
        """;

    private static string CreateReportWithContextId(string contextId) =>
        $$"""
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance" xmlns:test="http://test.com" xmlns:iso4217="http://www.xbrl.org/2003/iso4217">
          <xbrli:context id="{{contextId}}">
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
          <test:Element1 id="F1" contextRef="{{contextId}}" unitRef="RUB">1000</test:Element1>
        </xbrli:xbrl>
        """;

    private static string CreateComplexReport1() =>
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
          <xbrli:unit id="RUB">
            <xbrli:measure>iso4217:RUB</xbrli:measure>
          </xbrli:unit>
          <test:Element1 id="F1" contextRef="C1" unitRef="RUB">1000</test:Element1>
          <test:Element2 id="F2" contextRef="C1" unitRef="RUB">2000</test:Element2>
          <test:Element3 id="F3" contextRef="C1" unitRef="RUB">3000</test:Element3>
        </xbrli:xbrl>
        """;

    private static string CreateComplexReport2() =>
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
          <xbrli:unit id="RUB">
            <xbrli:measure>iso4217:RUB</xbrli:measure>
          </xbrli:unit>
          <test:Element1 id="F1" contextRef="C1" unitRef="RUB">1500</test:Element1>
          <test:Element2 id="F2" contextRef="C1" unitRef="RUB">2000</test:Element2>
          <test:Element4 id="F4" contextRef="C1" unitRef="RUB">4000</test:Element4>
        </xbrli:xbrl>
        """;
}
