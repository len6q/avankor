using MediatR;
using XbrlProcessor.Application.Abstractions;
using XbrlProcessor.Application.Common;
using XbrlProcessor.Application.Common.Keys;
using XbrlProcessor.Domain;

namespace XbrlProcessor.Application.Merging.MergeInstances;

public sealed class MergeInstancesHandler : IRequestHandler<MergeInstancesCommand, Result>
{
    private readonly IXbrlParser _parser;
    private readonly IXbrlSerializer _serializer;

    public MergeInstancesHandler(IXbrlParser parser, IXbrlSerializer serializer)
    {
        _parser = parser;
        _serializer = serializer;
    }

    public async Task<Result> Handle(MergeInstancesCommand request, CancellationToken cancellationToken)
    {
        var first = await _parser.ParseAsync(request.FirstFilePath, cancellationToken);
        if (!first.IsSuccess)
            return Result.Failure($"Failed to parse first file: {first.Error}");

        var second = await _parser.ParseAsync(request.SecondFilePath, cancellationToken);
        if (!second.IsSuccess)
            return Result.Failure($"Failed to parse second file: {second.Error}");

        var merged = MergeInstances(first.Value!, second.Value!);

        var serializeResult = _serializer.Serialize(merged, request.OutputFilePath);
        if (!serializeResult.IsSuccess)
            return Result.Failure($"Failed to serialize: {serializeResult.Error}");

        return Result.Success();
    }

    private static Instance MergeInstances(Instance first, Instance second)
    {
        var contextMapping = new Dictionary<string, string>();
        var unitMapping = new Dictionary<string, string>();

        var mergedContexts = MergeContexts(first.Contexts, second.Contexts, contextMapping);
        var mergedUnits = MergeUnits(first.Units, second.Units, unitMapping);
        var mergedFacts = MergeFacts(first.Facts, second.Facts, contextMapping, unitMapping);

        return new Instance
        {
            Contexts = mergedContexts,
            Units = mergedUnits,
            Facts = mergedFacts
        };
    }

    private static Contexts MergeContexts(
        Contexts first,
        Contexts second,
        Dictionary<string, string> mapping)
    {
        var merged = new Contexts();
        var usedIds = new HashSet<string>();
        var contextByKey = new Dictionary<ContextKey, string>();

        foreach (var context in first)
        {
            merged.Add(context);
            usedIds.Add(context.Id);
            mapping[context.Id] = context.Id;

            var key = new ContextKey(context);
            contextByKey[key] = context.Id;
        }

        foreach (var context in second)
        {
            var key = new ContextKey(context);

            if (contextByKey.TryGetValue(key, out var existingId))
            {
                mapping[context.Id] = existingId;
            }
            else
            {
                var newId = GenerateUniqueId(context.Id, usedIds);
                usedIds.Add(newId);
                mapping[context.Id] = newId;
                contextByKey[key] = newId;

                merged.Add(context with { Id = newId });
            }
        }

        return merged;
    }

    private static Units MergeUnits(
        Units first,
        Units second,
        Dictionary<string, string> mapping)
    {
        var merged = new Units();
        var usedIds = new HashSet<string>();
        var unitByKey = new Dictionary<UnitKey, string>();

        foreach (var unit in first)
        {
            merged.Add(unit);
            usedIds.Add(unit.Id);
            mapping[unit.Id] = unit.Id;

            var key = new UnitKey(unit);
            unitByKey[key] = unit.Id;
        }

        foreach (var unit in second)
        {
            var key = new UnitKey(unit);

            if (unitByKey.TryGetValue(key, out var existingId))
            {
                mapping[unit.Id] = existingId;
            }
            else
            {
                var newId = GenerateUniqueId(unit.Id, usedIds);
                usedIds.Add(newId);
                mapping[unit.Id] = newId;
                unitByKey[key] = newId;

                merged.Add(unit with { Id = newId });
            }
        }

        return merged;
    }

    private static Facts MergeFacts(
        Facts first,
        Facts second,
        Dictionary<string, string> contextMapping,
        Dictionary<string, string> unitMapping)
    {
        var merged = new Facts();
        var usedIds = new HashSet<string>();

        foreach (var fact in first)
        {
            merged.Add(fact);
            usedIds.Add(fact.Id);
        }

        foreach (var fact in second)
        {
            var newId = GenerateUniqueId(fact.Id, usedIds);
            usedIds.Add(newId);

            var newContextRef = contextMapping.GetValueOrDefault(fact.ContextRef, fact.ContextRef);
            var newUnitRef = fact.UnitRef is not null
                ? unitMapping.GetValueOrDefault(fact.UnitRef, fact.UnitRef)
                : null;

            merged.Add(fact with
            {
                Id = newId,
                ContextRef = newContextRef,
                UnitRef = newUnitRef
            });
        }

        return merged;
    }

    private static string GenerateUniqueId(string originalId, HashSet<string> usedIds)
    {
        if (!usedIds.Contains(originalId))
            return originalId;

        var counter = 1;
        string newId;
        do
        {
            newId = $"{originalId}_merged_{counter}";
            counter++;
        } while (usedIds.Contains(newId));

        return newId;
    }
}
