using XbrlProcessor.Domain;

namespace XbrlProcessor.Application.Common.Keys;

public sealed record UnitKey
{
    private readonly string _measure;
    private readonly string? _numerator;
    private readonly string? _denominator;

    public UnitKey(Unit unit)
    {
        _measure = unit.Measure;
        _numerator = unit.Numerator;
        _denominator = unit.Denominator;
    }
    
    public bool Equals(UnitKey? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return _measure == other._measure
               && _numerator == other._numerator
               && _denominator == other._denominator;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(
            _measure,
            _numerator,
            _denominator);
    }
}