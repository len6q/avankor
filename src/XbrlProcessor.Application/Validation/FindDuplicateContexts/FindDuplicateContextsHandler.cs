using MediatR;
using XbrlProcessor.Application.Abstractions;
using XbrlProcessor.Application.Common;
using XbrlProcessor.Application.Common.Keys;
using XbrlProcessor.Domain;

namespace XbrlProcessor.Application.Validation.FindDuplicateContexts;

public sealed class FindDuplicateContextsHandler
    : IRequestHandler<FindDuplicateContextsQuery, Result<DuplicateContextsResult>>
{
    private readonly IXbrlParser _parser;

    public FindDuplicateContextsHandler(IXbrlParser parser)
    {
        _parser = parser;
    }

    public async Task<Result<DuplicateContextsResult>> Handle(
        FindDuplicateContextsQuery request,
        CancellationToken cancellationToken)
    {
        var parseResult = await _parser.ParseAsync(request.FilePath, cancellationToken);
        if (!parseResult.IsSuccess)
            return Result<DuplicateContextsResult>.Failure(parseResult.Error!);

        var instance = parseResult.Value!;
        var duplicateGroups = FindDuplicates(instance.Contexts);

        var result = new DuplicateContextsResult
        {
            DuplicateGroups = duplicateGroups
        };

        return Result<DuplicateContextsResult>.Success(result);
    }

    private static List<DuplicateContextGroup> FindDuplicates(Contexts contexts)
    {
        var groups = contexts
            .GroupBy(c => new ContextKey(c))
            .Where(g => g.Count() > 1)
            .Select(g => new DuplicateContextGroup
            {
                ContextIds = g.Select(c => c.Id).ToList(),
                EntityValue = g.First().EntityValue,
                EntityScheme = g.First().EntityScheme,
                PeriodDescription = GetPeriodDescription(g.First()),
                ScenariosDescription = GetScenariosDescription(g.First())
            })
            .ToList();

        return groups;
    }

    private static string GetPeriodDescription(Context context)
    {
        if (context.PeriodInstant.HasValue)
            return $"Instant: {context.PeriodInstant.Value:yyyy-MM-dd}";

        if (context.PeriodStartDate.HasValue && context.PeriodEndDate.HasValue)
            return $"Period: {context.PeriodStartDate.Value:yyyy-MM-dd} to {context.PeriodEndDate.Value:yyyy-MM-dd}";

        if (context.PeriodForever)
            return "Forever";

        return "Unknown";
    }

    private static string GetScenariosDescription(Context context)
    {
        if (context.Scenarios.Count == 0)
            return "No scenarios";

        var descriptions = context.Scenarios.Select(s =>
            $"{s.DimensionType}[{s.DimensionName}]={s.DimensionValue}");

        return string.Join("; ", descriptions);
    }
}