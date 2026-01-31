namespace XbrlProcessor.Application.Comparison.CompareInstances;

public sealed record ComparisonResult
{
    public required List<FactDifference> MissingFacts { get; init; }
    public required List<FactDifference> NewFacts { get; init; }
    public required List<FactChange> ChangedFacts { get; init; }
}

public sealed record FactDifference
{
    public required string Id { get; init; }
    public required string ElementName { get; init; }
    public required string ContextDescription { get; init; }
    public required string Value { get; init; }
}

public sealed record FactChange
{
    public required string ElementName { get; init; }
    public required string ContextDescription { get; init; }
    public required string OldValue { get; init; }
    public required string NewValue { get; init; }
    public required string FirstId { get; init; }
    public required string SecondId { get; init; }
}
