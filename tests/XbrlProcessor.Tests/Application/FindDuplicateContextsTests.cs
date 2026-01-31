using FluentAssertions;
using XbrlProcessor.Application.Abstractions;
using XbrlProcessor.Application.Validation.FindDuplicateContexts;
using XbrlProcessor.Infrastructure.Parsers;

namespace XbrlProcessor.Tests.Application;

public sealed class FindDuplicateContextsTests
{
    private readonly IXbrlParser _parser = new XbrlParser();

    [Fact]
    public async Task Handle_WithNoDuplicates_ShouldReturnEmptyList()
    {
        var xml = CreateXbrlWithUniqueContexts();
        var filePath = CreateTempFile(xml);
        var handler = new FindDuplicateContextsHandler(_parser);
        var query = new FindDuplicateContextsQuery(filePath);

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.DuplicateGroups.Should().BeEmpty();
        result.Value.TotalDuplicates.Should().Be(0);

        File.Delete(filePath);
    }

    [Fact]
    public async Task Handle_WithDuplicateContexts_ShouldFindDuplicates()
    {
        var xml = CreateXbrlWithDuplicateContexts();
        var filePath = CreateTempFile(xml);
        var handler = new FindDuplicateContextsHandler(_parser);
        var query = new FindDuplicateContextsQuery(filePath);

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.DuplicateGroups.Should().HaveCount(1);
        result.Value.TotalDuplicates.Should().Be(1);

        var group = result.Value.DuplicateGroups[0];
        group.ContextIds.Should().HaveCount(2);
        group.ContextIds.Should().Contain(new[] { "C1", "C2" });

        File.Delete(filePath);
    }

    [Fact]
    public async Task Handle_WithMultipleDuplicateGroups_ShouldFindAll()
    {
        var xml = CreateXbrlWithMultipleDuplicateGroups();
        var filePath = CreateTempFile(xml);
        var handler = new FindDuplicateContextsHandler(_parser);
        var query = new FindDuplicateContextsQuery(filePath);

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.DuplicateGroups.Should().HaveCount(2);
        result.Value.TotalDuplicates.Should().Be(3);

        File.Delete(filePath);
    }

    [Fact]
    public async Task Handle_WithDifferentScenarios_ShouldNotBeDuplicates()
    {
        var xml = CreateXbrlWithDifferentScenarios();
        var filePath = CreateTempFile(xml);
        var handler = new FindDuplicateContextsHandler(_parser);
        var query = new FindDuplicateContextsQuery(filePath);

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.DuplicateGroups.Should().BeEmpty();

        File.Delete(filePath);
    }

    [Fact]
    public async Task Handle_WithNonExistentFile_ShouldReturnFailure()
    {
        var handler = new FindDuplicateContextsHandler(_parser);
        var query = new FindDuplicateContextsQuery("non_existent_file.xbrl");

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("File not found");
    }

    private static string CreateTempFile(string content)
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, content);
        return path;
    }

    private static string CreateXbrlWithUniqueContexts() =>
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
          <xbrli:context id="C2">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">123456789</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-03-31</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
        </xbrli:xbrl>
        """;

    private static string CreateXbrlWithDuplicateContexts() =>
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
          <xbrli:context id="C2">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">123456789</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-04-30</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
        </xbrli:xbrl>
        """;

    private static string CreateXbrlWithMultipleDuplicateGroups() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance">
          <xbrli:context id="C1">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">111111111</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-04-30</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
          <xbrli:context id="C2">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">111111111</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-04-30</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
          <xbrli:context id="C3">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">222222222</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-03-31</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
          <xbrli:context id="C4">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">222222222</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-03-31</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
          <xbrli:context id="C5">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">222222222</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-03-31</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
        </xbrli:xbrl>
        """;

    private static string CreateXbrlWithDifferentScenarios() =>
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
              <xbrldi:typedMember dimension="dim:Axis1">
                <dim:Code1>Value1</dim:Code1>
              </xbrldi:typedMember>
            </xbrli:scenario>
          </xbrli:context>
          <xbrli:context id="C2">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">123456789</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-04-30</xbrli:instant>
            </xbrli:period>
            <xbrli:scenario>
              <xbrldi:typedMember dimension="dim:Axis1">
                <dim:Code1>Value2</dim:Code1>
              </xbrldi:typedMember>
            </xbrli:scenario>
          </xbrli:context>
        </xbrli:xbrl>
        """;
}
