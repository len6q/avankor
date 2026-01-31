using XbrlProcessor.Domain;

namespace XbrlProcessor.Application.Common.Keys;

public sealed record FactKey
{
    private readonly string _elementName;
    private readonly string _entityScheme;
    private readonly string _entityValue;
    private readonly DateTime? _periodInstant;
    private readonly DateTime? _periodStartDate;
    private readonly DateTime? _periodEndDate;
    private readonly bool _periodForever;
    private readonly string _scenariosHash;

    public FactKey(string elementName, Context context)
    {
        _elementName = elementName;
        _entityScheme = context.EntityScheme;
        _entityValue = context.EntityValue;
        _periodInstant = context.PeriodInstant;
        _periodStartDate = context.PeriodStartDate;
        _periodEndDate = context.PeriodEndDate;
        _periodForever = context.PeriodForever;
        _scenariosHash = GetScenariosHash(context.Scenarios);
    }

    private static string GetScenariosHash(Scenarios scenarios)
    {
        var sorted = scenarios
            .OrderBy(s => s.DimensionType)
            .ThenBy(s => s.DimensionName)
            .ThenBy(s => s.DimensionCode)
            .ThenBy(s => s.DimensionValue);

        var parts = sorted.Select(s =>
            $"{s.DimensionType}|{s.DimensionName}|{s.DimensionCode}|{s.DimensionValue}");

        return string.Join("||", parts);
    }
    
    public bool Equals(FactKey? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return _elementName == other._elementName
               && _entityScheme == other._entityScheme
               && _entityValue == other._entityValue
               && _periodInstant == other._periodInstant
               && _periodStartDate == other._periodStartDate
               && _periodEndDate == other._periodEndDate
               && _periodForever == other._periodForever
               && _scenariosHash == other._scenariosHash;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(
            _elementName,
            _entityScheme,
            _entityValue,
            _periodInstant,
            _periodStartDate,
            _periodEndDate,
            _periodForever,
            _scenariosHash);
    }
}