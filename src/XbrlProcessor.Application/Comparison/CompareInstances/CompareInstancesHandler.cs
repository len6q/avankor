using MediatR;
using XbrlProcessor.Application.Abstractions;
using XbrlProcessor.Application.Common;
using XbrlProcessor.Application.Common.Keys;
using XbrlProcessor.Domain;

namespace XbrlProcessor.Application.Comparison.CompareInstances;

public sealed class CompareInstancesHandler
    : IRequestHandler<CompareInstancesQuery, Result<ComparisonResult>>
{
    private readonly IXbrlParser _parser;

    public CompareInstancesHandler(IXbrlParser parser)
    {
        _parser = parser;
    }

    public async Task<Result<ComparisonResult>> Handle(
        CompareInstancesQuery request,
        CancellationToken cancellationToken)
    {
        var first = await _parser.ParseAsync(request.FirstFilePath, cancellationToken);
        if (!first.IsSuccess)
            return Result<ComparisonResult>.Failure($"Failed to parse first file: {first.Error}");

        var second = await _parser.ParseAsync(request.SecondFilePath, cancellationToken);
        if (!second.IsSuccess)
            return Result<ComparisonResult>.Failure($"Failed to parse second file: {second.Error}");

        var comparison = CompareFacts(first.Value!, second.Value!);

        return Result<ComparisonResult>.Success(comparison);
    }

    private static ComparisonResult CompareFacts(Instance first, Instance second)
    {
        var firstFactsByKey = BuildFactDictionary(first);
        var secondFactsByKey = BuildFactDictionary(second);

        var missingFacts = new List<FactDifference>();
        var newFacts = new List<FactDifference>();
        var changedFacts = new List<FactChange>();

        foreach (var (key, firstFact) in firstFactsByKey)
        {
            if (!secondFactsByKey.TryGetValue(key, out var secondFact))
            {
                missingFacts.Add(new FactDifference
                {
                    Id = firstFact.Id,
                    ElementName = firstFact.ElementName,
                    ContextDescription = GetContextDescription(firstFact.Context),
                    Value = firstFact.Value
                });
            }
            else if (firstFact.Value != secondFact.Value)
            {
                changedFacts.Add(new FactChange
                {
                    ElementName = firstFact.ElementName,
                    ContextDescription = GetContextDescription(firstFact.Context),
                    OldValue = firstFact.Value,
                    NewValue = secondFact.Value,
                    FirstId = firstFact.Id,
                    SecondId = secondFact.Id
                });
            }
        }

        foreach (var (key, secondFact) in secondFactsByKey)
        {
            if (!firstFactsByKey.ContainsKey(key))
            {
                newFacts.Add(new FactDifference
                {
                    Id = secondFact.Id,
                    ElementName = secondFact.ElementName,
                    ContextDescription = GetContextDescription(secondFact.Context),
                    Value = secondFact.Value
                });
            }
        }

        return new ComparisonResult
        {
            MissingFacts = missingFacts,
            NewFacts = newFacts,
            ChangedFacts = changedFacts
        };
    }

    private static Dictionary<FactKey, EnrichedFact> BuildFactDictionary(Instance instance)
    {
        var contextById = instance.Contexts.ToDictionary(c => c.Id);
        var result = new Dictionary<FactKey, EnrichedFact>();

        foreach (var fact in instance.Facts)
        {
            if (!contextById.TryGetValue(fact.ContextRef, out var context))
                continue;

            var enrichedFact = new EnrichedFact(fact, context);
            var key = new FactKey(fact.ElementName, context);

            result.TryAdd(key, enrichedFact);
        }

        return result;
    }

    private static string GetContextDescription(Context? context)
    {
        if (context is null)
            return "Unknown context";

        var parts = new List<string>
        {
            $"Entity: {context.EntityValue}"
        };

        if (context.PeriodInstant.HasValue)
            parts.Add($"Instant: {context.PeriodInstant.Value:yyyy-MM-dd}");
        else if (context.PeriodStartDate.HasValue && context.PeriodEndDate.HasValue)
            parts.Add($"Period: {context.PeriodStartDate.Value:yyyy-MM-dd} to {context.PeriodEndDate.Value:yyyy-MM-dd}");

        if (context.Scenarios.Count > 0)
        {
            var scenarios = context.Scenarios
                .Select(s => $"{s.DimensionName}={s.DimensionValue}")
                .Take(2);
            parts.Add($"Scenarios: {string.Join(", ", scenarios)}");
        }

        return string.Join("; ", parts);
    }

    private sealed record EnrichedFact(Fact Fact, Context Context)
    {
        public string Id => Fact.Id;
        public string ElementName => Fact.ElementName;
        public string Value => Fact.Value;
    }
}
