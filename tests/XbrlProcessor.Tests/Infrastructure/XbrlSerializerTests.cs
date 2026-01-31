using FluentAssertions;
using XbrlProcessor.Domain;
using XbrlProcessor.Infrastructure.Parsers;
using XbrlProcessor.Infrastructure.Serializers;

namespace XbrlProcessor.Tests.Infrastructure;

public sealed class XbrlSerializerTests
{
    private readonly XbrlSerializer _serializer = new();
    private readonly XbrlParser _parser = new();

    [Fact]
    public void Serialize_WithValidInstance_ShouldCreateValidXml()
    {
        var instance = CreateSampleInstance();
        var outputPath = Path.GetTempFileName();

        var result = _serializer.Serialize(instance, outputPath);

        result.IsSuccess.Should().BeTrue();
        File.Exists(outputPath).Should().BeTrue();

        var content = File.ReadAllText(outputPath);
        content.Should().Contain("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        content.Should().Contain("<xbrli:xbrl");
        content.Should().Contain("xmlns:xbrli=\"http://www.xbrl.org/2003/instance\"");

        File.Delete(outputPath);
    }

    [Fact]
    public void SerializeToString_WithValidInstance_ShouldReturnXmlString()
    {
        var instance = CreateSampleInstance();

        var result = _serializer.SerializeToString(instance);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNullOrWhiteSpace();
        result.Value!.Should().Contain("<xbrli:xbrl");
    }

    [Fact]
    public void Serialize_WithContextInstant_ShouldSerializeCorrectly()
    {
        var instance = new Instance
        {
            Contexts = new Contexts
            {
                new Context
                {
                    Id = "C1",
                    EntityValue = "123456789",
                    EntityScheme = "http://test.com",
                    PeriodInstant = new DateTime(2019, 4, 30)
                }
            }
        };

        var result = _serializer.SerializeToString(instance);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Should().Contain("<xbrli:instant>2019-04-30</xbrli:instant>");
    }

    [Fact]
    public void Serialize_WithContextPeriod_ShouldSerializeCorrectly()
    {
        var instance = new Instance
        {
            Contexts = new Contexts
            {
                new Context
                {
                    Id = "C1",
                    EntityValue = "123456789",
                    EntityScheme = "http://test.com",
                    PeriodStartDate = new DateTime(2019, 4, 1),
                    PeriodEndDate = new DateTime(2019, 4, 30)
                }
            }
        };

        var result = _serializer.SerializeToString(instance);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Should().Contain("<xbrli:startDate>2019-04-01</xbrli:startDate>");
        result.Value.Should().Contain("<xbrli:endDate>2019-04-30</xbrli:endDate>");
    }

    [Fact]
    public void Serialize_WithContextForever_ShouldSerializeCorrectly()
    {
        var instance = new Instance
        {
            Contexts = new Contexts
            {
                new Context
                {
                    Id = "C1",
                    EntityValue = "123456789",
                    EntityScheme = "http://test.com",
                    PeriodForever = true
                }
            }
        };

        var result = _serializer.SerializeToString(instance);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Should().Contain("<xbrli:forever");
    }

    [Fact]
    public void Serialize_WithScenarios_ShouldSerializeCorrectly()
    {
        var instance = new Instance
        {
            Contexts = new Contexts
            {
                new Context
                {
                    Id = "C1",
                    EntityValue = "123456789",
                    EntityScheme = "http://test.com",
                    PeriodInstant = new DateTime(2019, 4, 30),
                    Scenarios = new Scenarios
                    {
                        new Scenario
                        {
                            DimensionType = "typedMember",
                            DimensionName = "dim:TestAxis",
                            DimensionCode = "TestCode",
                            DimensionValue = "TestValue"
                        }
                    }
                }
            }
        };

        var result = _serializer.SerializeToString(instance);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Should().Contain("<xbrli:scenario>");
        result.Value.Should().Contain("typedMember");
        result.Value.Should().Contain("dim:TestAxis");
    }

    [Fact]
    public void Serialize_WithUnit_ShouldSerializeCorrectly()
    {
        var instance = new Instance
        {
            Units = new Units
            {
                new Unit
                {
                    Id = "RUB",
                    Measure = "iso4217:RUB"
                }
            }
        };

        var result = _serializer.SerializeToString(instance);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Should().Contain("<xbrli:unit id=\"RUB\">");
        result.Value.Should().Contain("<xbrli:measure>iso4217:RUB</xbrli:measure>");
    }

    [Fact]
    public void Serialize_WithFact_ShouldSerializeCorrectly()
    {
        var instance = new Instance
        {
            Contexts = new Contexts
            {
                new Context
                {
                    Id = "C1",
                    EntityValue = "123456789",
                    EntityScheme = "http://test.com",
                    PeriodInstant = new DateTime(2019, 4, 30)
                }
            },
            Units = new Units
            {
                new Unit { Id = "RUB", Measure = "iso4217:RUB" }
            },
            Facts = new Facts
            {
                new Fact
                {
                    Id = "F1",
                    ElementName = "TestElement",
                    ContextRef = "C1",
                    UnitRef = "RUB",
                    Decimals = 2,
                    Value = "1000.50"
                }
            }
        };

        var result = _serializer.SerializeToString(instance);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Should().Contain("contextRef=\"C1\"");
        result.Value.Should().Contain("unitRef=\"RUB\"");
        result.Value.Should().Contain("decimals=\"2\"");
        result.Value.Should().Contain("1000.50");
    }

    [Fact]
    public async Task Serialize_ThenParse_ShouldRoundTripCorrectly()
    {
        var instance = CreateCompleteInstance();
        var outputPath = Path.GetTempFileName();

        var serializeResult = _serializer.Serialize(instance, outputPath);
        serializeResult.IsSuccess.Should().BeTrue();

        var parseResult = await _parser.ParseAsync(outputPath);
        parseResult.IsSuccess.Should().BeTrue();

        var parsed = parseResult.Value!;
        parsed.Contexts.Should().HaveCount(instance.Contexts.Count);
        parsed.Units.Should().HaveCount(instance.Units.Count);
        parsed.Facts.Should().HaveCount(instance.Facts.Count);

        File.Delete(outputPath);
    }

    [Fact]
    public void Serialize_WithInvalidPath_ShouldReturnFailure()
    {
        var instance = CreateSampleInstance();
        var invalidPath = "Z:\\nonexistent\\path\\file.xbrl";

        var result = _serializer.Serialize(instance, invalidPath);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Serialization failed");
    }

    private static Instance CreateSampleInstance()
    {
        return new Instance
        {
            Contexts = new Contexts
            {
                new Context
                {
                    Id = "C1",
                    EntityValue = "123456789",
                    EntityScheme = "http://test.com",
                    PeriodInstant = new DateTime(2019, 4, 30)
                }
            },
            Units = new Units
            {
                new Unit { Id = "RUB", Measure = "iso4217:RUB" }
            },
            Facts = new Facts
            {
                new Fact
                {
                    Id = "F1",
                    ElementName = "TestElement",
                    ContextRef = "C1",
                    UnitRef = "RUB",
                    Value = "1000"
                }
            }
        };
    }

    private static Instance CreateCompleteInstance()
    {
        return new Instance
        {
            Contexts = new Contexts
            {
                new Context
                {
                    Id = "C1",
                    EntityValue = "111111111",
                    EntityScheme = "http://test.com",
                    PeriodInstant = new DateTime(2019, 4, 30),
                    Scenarios = new Scenarios
                    {
                        new Scenario
                        {
                            DimensionType = "typedMember",
                            DimensionName = "dim:Axis1",
                            DimensionCode = "Code1",
                            DimensionValue = "Value1"
                        }
                    }
                },
                new Context
                {
                    Id = "C2",
                    EntityValue = "222222222",
                    EntityScheme = "http://test.com",
                    PeriodStartDate = new DateTime(2019, 4, 1),
                    PeriodEndDate = new DateTime(2019, 4, 30)
                }
            },
            Units = new Units
            {
                new Unit { Id = "RUB", Measure = "iso4217:RUB" },
                new Unit { Id = "pure", Measure = "xbrli:pure" }
            },
            Facts = new Facts
            {
                new Fact
                {
                    Id = "F1",
                    ElementName = "Element1",
                    ContextRef = "C1",
                    UnitRef = "RUB",
                    Decimals = 2,
                    Value = "1000.50"
                },
                new Fact
                {
                    Id = "F2",
                    ElementName = "Element2",
                    ContextRef = "C2",
                    UnitRef = "pure",
                    Value = "100"
                }
            }
        };
    }
}
