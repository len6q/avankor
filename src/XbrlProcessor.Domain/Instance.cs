namespace XbrlProcessor.Domain
{
    /// <summary>
    /// Модель записи инстанса (файла отчета)
    /// </summary>
    /// <remarks>Таблица ReportInstances</remarks>
    public record Instance
    {
        /// <summary>Коллекция контекстов (context)</summary>
        /// <see>xbrli:context</see>
        public Contexts Contexts { get; init; } = [];

        /// <summary>Коллекция единиц измерения (unit)</summary>
        /// <see>xbrli:unit</see>
        public Units Units { get; init; } = [];

        /// <summary>Коллекция фактов (fact)</summary>
        public Facts Facts { get; init; } = [];
    }
}