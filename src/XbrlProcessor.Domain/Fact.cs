using System.Collections.ObjectModel;

namespace XbrlProcessor.Domain
{
    /* XBRL definition
     * namespace: http://www.xbrl.org/2003/instance
     * file path: www.xbrl.org\2003\xbrl-instance-2003-12-31.xsd

    */

    public record Fact
    {
        /// <summary>Идентификатор фактов (значений отчета)</summary>
        /// <see>xbrli:unit/[@id]</see>
        public required string Id { get; init; }

        /// <summary>Ссылка на контекст</summary>
        /// <see>xbrli:unit/[@contextRef]</see>
        public required string ContextRef { get; init; }

        /// <summary>Используемые контекст</summary>
        public Context? Context { get; init; }

        /// <summary>Ссылка на единицу измерения</summary>
        /// <see>xbrli:unit/[@unitRef]</see>
        public required string UnitRef { get; init; }

        /// <summary>Используемые юнит</summary>
        public Unit? Unit { get; init; }

        /// <summary>Точность измерения</summary>
        /// <see>xbrli:unit/[@decimals]</see>
        public int? Decimals { get; init; }

        /// <summary>Точность значения</summary>
        /// <see>xbrli:unit/[@precision]</see>
        public int? Precision { get; init; }

        /// <summary>Значение</summary>
        /// <see>xbrli:unit/*</see>
        public required string Value { get; init; }

        public required string ElementName { get; init; }
    }

    public class Facts : Collection<Fact>
    {
    }
}