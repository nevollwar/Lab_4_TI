namespace WpEngine.Core.BooleanLogic.Equivalence;

/// <summary>
/// Результат проверки эквивалентности двух булевых функций (ЛР-4).
/// </summary>
/// <param name="AreEquivalent">true — функции эквивалентны на всех наборах.</param>
/// <param name="CounterwordIndex">Индекс первого различающего набора, или null.</param>
/// <param name="CounterwordValues">Значения переменных на контр-слове, или null.</param>
/// <param name="ValueOnFirst">Значение первой функции на контр-слове, или null.</param>
/// <param name="ValueOnSecond">Значение второй функции на контр-слове, или null.</param>
public record EquivalenceResult(
    bool AreEquivalent,
    int? CounterwordIndex,
    IReadOnlyDictionary<string, bool>? CounterwordValues,
    bool? ValueOnFirst,
    bool? ValueOnSecond
)
{
    /// <summary>Текстовое описание контр-слова для UI.</summary>
    public string CounterwordText()
    {
        if (AreEquivalent || CounterwordValues is null)
            return "Контр-слова нет — функции эквивалентны.";

        string set = string.Join(", ",
            CounterwordValues.Select(kv => $"{kv.Key}={(kv.Value ? 1 : 0)}"));

        return $"Набор #{CounterwordIndex}: ({set}) → f1={(ValueOnFirst == true ? 1 : 0)}, f2={(ValueOnSecond == true ? 1 : 0)}";
    }
}
