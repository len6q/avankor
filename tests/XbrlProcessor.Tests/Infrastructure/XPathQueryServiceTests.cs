using FluentAssertions;
using XbrlProcessor.Infrastructure.Services;

namespace XbrlProcessor.Tests.Infrastructure;

public sealed class XPathQueryServiceTests
{
    private readonly XPathQueryService _service = new();

    [Fact]
    public void ExecuteQuery_WithValidXPathAndFile_ShouldReturnResults()
    {
        var xml = CreateSampleXbrl();
        var filePath = CreateTempFile(xml);
        var xpath = "//xbrli:context[@id='C1']";

        var result = _service.ExecuteQuery(filePath, xpath);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(1);
        result.Value![0].Should().Be("C1");

        File.Delete(filePath);
    }

    [Fact]
    public void ExecuteQuery_WithInstantPeriod_ShouldFindMatchingContexts()
    {
        var xml = CreateXbrlWithMultipleContexts();
        var filePath = CreateTempFile(xml);
        var xpath = "//xbrli:context[xbrli:period/xbrli:instant = '2019-04-30']";

        var result = _service.ExecuteQuery(filePath, xpath);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(2);
        result.Value.Should().Contain("C1");
        result.Value.Should().Contain("C3");

        File.Delete(filePath);
    }

    [Fact]
    public void ExecuteQuery_WithNoScenario_ShouldFindMatchingContexts()
    {
        var xml = CreateXbrlWithScenarios();
        var filePath = CreateTempFile(xml);
        var xpath = "//xbrli:context[not(xbrli:scenario)]";

        var result = _service.ExecuteQuery(filePath, xpath);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(1);
        result.Value![0].Should().Be("C1");

        File.Delete(filePath);
    }

    [Fact]
    public void ExecuteQuery_WithDimensionAttribute_ShouldFindMatchingContexts()
    {
        var xml = CreateXbrlWithScenarios();
        var filePath = CreateTempFile(xml);
        var xpath = "//xbrli:context[xbrli:scenario//*[@dimension='dim-int:TestAxis']]";

        var result = _service.ExecuteQuery(filePath, xpath);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(1);
        result.Value![0].Should().Be("C2");

        File.Delete(filePath);
    }

    [Fact]
    public void ExecuteQuery_WithNoMatches_ShouldReturnEmptyList()
    {
        var xml = CreateSampleXbrl();
        var filePath = CreateTempFile(xml);
        var xpath = "//xbrli:context[@id='NonExistent']";

        var result = _service.ExecuteQuery(filePath, xpath);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();

        File.Delete(filePath);
    }

    [Fact]
    public void ExecuteQuery_WithNonExistentFile_ShouldReturnFailure()
    {
        var xpath = "//xbrli:context";

        var result = _service.ExecuteQuery("nonexistent.xbrl", xpath);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("File not found");
    }

    [Fact]
    public void ExecuteQuery_WithInvalidXPath_ShouldReturnFailure()
    {
        var xml = CreateSampleXbrl();
        var filePath = CreateTempFile(xml);
        var invalidXPath = "//[@invalid syntax";

        var result = _service.ExecuteQuery(filePath, invalidXPath);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("XPath query failed");

        File.Delete(filePath);
    }

    [Fact]
    public void ExecuteQuery_WithComplexXPath_ShouldHandleCorrectly()
    {
        var xml = CreateXbrlWithMultipleContexts();
        var filePath = CreateTempFile(xml);
        var xpath = "//xbrli:context[xbrli:entity/xbrli:identifier='123456789' and xbrli:period/xbrli:instant='2019-04-30']";

        var result = _service.ExecuteQuery(filePath, xpath);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(1);
        result.Value![0].Should().Be("C1");

        File.Delete(filePath);
    }

    private static string CreateTempFile(string content)
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, content);
        return path;
    }

    private static string CreateSampleXbrl() =>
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

    private static string CreateXbrlWithMultipleContexts() =>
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
              <xbrli:identifier scheme="http://test.com">987654321</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-03-31</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
          <xbrli:context id="C3">
            <xbrli:entity>
              <xbrli:identifier scheme="http://test.com">555555555</xbrli:identifier>
            </xbrli:entity>
            <xbrli:period>
              <xbrli:instant>2019-04-30</xbrli:instant>
            </xbrli:period>
          </xbrli:context>
        </xbrli:xbrl>
        """;

    private static string CreateXbrlWithScenarios() =>
        """
        <?xml version="1.0"?>
        <xbrli:xbrl xmlns:xbrli="http://www.xbrl.org/2003/instance" xmlns:xbrldi="http://xbrl.org/2006/xbrldi" xmlns:dim-int="http://www.cbr.ru/xbrl/udr/dim/dim-int">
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
              <xbrli:instant>2019-04-30</xbrli:instant>
            </xbrli:period>
            <xbrli:scenario>
              <xbrldi:typedMember dimension="dim-int:TestAxis">
                <dim-int:TestCode>TestValue</dim-int:TestCode>
              </xbrldi:typedMember>
            </xbrli:scenario>
          </xbrli:context>
        </xbrli:xbrl>
        """;
}
