using FluentAssertions;
using XbrlProcessor.Application.Abstractions;
using XbrlProcessor.Application.Merging.MergeInstances;
using XbrlProcessor.Infrastructure.Parsers;
using XbrlProcessor.Infrastructure.Serializers;

namespace XbrlProcessor.Tests.Application;

public sealed class MergeInstancesTests
{
    private readonly IXbrlParser _parser = new XbrlParser();
    private readonly IXbrlSerializer _serializer = new XbrlSerializer();

    [Fact]
    public async Task Handle_WithTwoValidFiles_ShouldMergeSuccessfully()
    {
        var xml1 = CreateFirstReport();
        var xml2 = CreateSecondReport();
        var file1 = CreateTempFile(xml1);
        var file2 = CreateTempFile(xml2);
        var outputFile = Path.GetTempFileName();

        var handler = new MergeInstancesHandler(_parser, _serializer);
        var command = new MergeInstancesCommand(file1, file2, outputFile);

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        File.Exists(outputFile).Should().BeTrue();

        var merged = await _parser.ParseAsync(outputFile);
        merged.IsSuccess.Should().BeTrue();
        merged.Value!.Contexts.Should().HaveCount(2);
        merged.Value.Units.Should().HaveCount(2);
        merged.Value.Facts.Should().HaveCount(4);

        File.Delete(file1);
        File.Delete(file2);
        File.Delete(outputFile);
    }

    [Fact]
    public async Task Handle_WithDuplicateContexts_ShouldDeduplicateContexts()
    {
        var xml1 = CreateReportWithContext("C1", "123456789", "2019-04-30");
        var xml2 = CreateReportWithContext("C2", "123456789", "2019-04-30");
        var file1 = CreateTempFile(xml1);
        var file2 = CreateTempFile(xml2);
        var outputFile = Path.GetTempFileName();

        var handler = new MergeInstancesHandler(_parser, _serializer);
        var command = new MergeInstancesCommand(file1, file2, outputFile);

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();

        var merged = await _parser.ParseAsync(outputFile);
        merged.Value!.Contexts.Should().HaveCount(1);

        File.Delete(file1);
        File.Delete(file2);
        File.Delete(outputFile);
    }

    [Fact]
    public async Task Handle_WithConflictingIds_ShouldGenerateNewIds()
    {
        var xml1 = CreateReportWithContext("C1", "111111111", "2019-04-30");
        var xml2 = CreateReportWithContext("C1", "222222222", "2019-04-30");
        var file1 = CreateTempFile(xml1);
        var file2 = CreateTempFile(xml2);
        var outputFile = Path.GetTempFileName();

        var handler = new MergeInstancesHandler(_parser, _serializer);
        var command = new MergeInstancesCommand(file1, file2, outputFile);

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();

        var merged = await _parser.ParseAsync(outputFile);
        merged.Value!.Contexts.Should().HaveCount(2);
        var ids = merged.Value.Contexts.Select(c => c.Id).ToList();
        ids.Should().Contain("C1");
        ids.Should().Contain("C1_merged_1");

        File.Delete(file1);
        File.Delete(file2);
        File.Delete(outputFile);
    }

    [Fact]
    public async Task Handle_WithMergedFacts_ShouldUpdateContextReferences()
    {
        var xml1 = CreateCompleteReport1();
        var xml2 = CreateCompleteReport2();
        var file1 = CreateTempFile(xml1);
        var file2 = CreateTempFile(xml2);
        var outputFile = Path.GetTempFileName();

        var handler = new MergeInstancesHandler(_parser, _serializer);
        var command = new MergeInstancesCommand(file1, file2, outputFile);

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();

        var merged = await _parser.ParseAsync(outputFile);
        merged.Value!.Facts.Should().HaveCount(4);
        merged.Value.Facts.Should().AllSatisfy(f =>
        {
            merged.Value.Contexts.Select(c => c.Id).Should().Contain(f.ContextRef);
        });

        File.Delete(file1);
        File.Delete(file2);
        File.Delete(outputFile);
    }

    [Fact]
    public async Task Handle_WithInvalidFirstFile_ShouldReturnFailure()
    {
        var handler = new MergeInstancesHandler(_parser, _serializer);
        var command = new MergeInstancesCommand("invalid1.xbrl", "invalid2.xbrl", "output.xbrl");

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Failed to parse first file");
    }

    private static string CreateTempFile(string content)
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, content);
        return path;
    }

    private static string CreateFirstReport() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance" xmlns:test="http://test.com" xmlns:iso4217="http://www.xbrl.org/2003/iso4217">
          <xbrli:context id="C1">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">111111111</xbrli:identifier>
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

    private static string CreateSecondReport() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance" xmlns:test="http://test.com" xmlns:iso4217="http://www.xbrl.org/2003/iso4217">
          <xbrli:context id="C2">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">222222222</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-03-31</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
          <xbrli:unit id="pure">
            <xbrli:measure>xbrli:pure</xbrli:measure>
          </xbrli:unit>
          <test:Element3 id="F3" contextRef="C2" unitRef="pure">3000</test:Element3>
          <test:Element4 id="F4" contextRef="C2" unitRef="pure">4000</test:Element4>
        </xbrli:xbrl>
        """;

    private static string CreateReportWithContext(string contextId, string entityValue, string instant) =>
        $$"""
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance">
          <xbrli:context id="{{contextId}}">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">{{entityValue}}</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>{{instant}}</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
        </xbrli:xbrl>
        """;

    private static string CreateCompleteReport1() =>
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

    private static string CreateCompleteReport2() =>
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
          <test:Element3 id="F3" contextRef="C1" unitRef="RUB">3000</test:Element3>
          <test:Element4 id="F4" contextRef="C1" unitRef="RUB">4000</test:Element4>
        </xbrli:xbrl>
        """;
}
