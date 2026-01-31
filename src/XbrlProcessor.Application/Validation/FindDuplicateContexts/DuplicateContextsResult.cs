namespace XbrlProcessor.Application.Validation.FindDuplicateContexts;

public sealed record DuplicateContextsResult
{
    public required List<DuplicateContextGroup> DuplicateGroups { get; init; }
    public int TotalDuplicates => DuplicateGroups.Sum(g => g.ContextIds.Count - 1);
}

public sealed record DuplicateContextGroup
{
    public required List<string> ContextIds { get; init; }
    public required string EntityValue { get; init; }
    public required string EntityScheme { get; init; }
    public required string PeriodDescription { get; init; }
    public required string ScenariosDescription { get; init; }
}
