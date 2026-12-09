using WpEngine.Core.BooleanLogic.DnfKnf;
using WpEngine.Core.BooleanLogic.Equivalence;
using WpEngine.Core.BooleanLogic.TruthTable;

namespace WpEngine.Core.BooleanLogic.Presets;

/// <summary>
/// Агрегированный вывод одного пресета ЛР-4.
/// </summary>
/// <param name="Title">Заголовок пресета для UI.</param>
/// <param name="Description">Пояснение пресета на русском языке.</param>
/// <param name="Formula">Исходная формула (null для пресета по номеру).</param>
/// <param name="Table">Таблица истинности.</param>
/// <param name="DnfKnf">ДНФ и КНФ.</param>
/// <param name="Equivalence">Результат проверки эквивалентности (только для пресета 3).</param>
public record BooleanPreset(
    string Title,
    string Description,
    string? Formula,
    TruthTableResult Table,
    DnfKnfResult DnfKnf,
    EquivalenceResult? Equivalence
);
