using WpEngine.Core.BooleanLogic.TruthTable;

namespace WpEngine.Core.BooleanLogic.Equivalence;

/// <summary>
/// Проверяет эквивалентность двух булевых функций по таблицам истинности (ЛР-4).
/// При несовпадении возвращает первый различающий набор — контр-слово.
/// </summary>
public sealed class EquivalenceChecker
{
    /// <summary>Сравнивает столбцы значений двух таблиц.</summary>
    public EquivalenceResult Check(TruthTableResult first, TruthTableResult second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        if (first.RowCount != second.RowCount)
            throw new ArgumentException(
                $"Таблицы имеют разное число строк: {first.RowCount} и {second.RowCount}.");

        if (!first.Variables.SequenceEqual(second.Variables, StringComparer.Ordinal))
            throw new ArgumentException(
                $"Переменные таблиц не совпадают: " +
                $"[{string.Join(", ", first.Variables)}] vs [{string.Join(", ", second.Variables)}].");

        for (int k = 0; k < first.RowCount; k++)
        {
            bool f1 = first.Rows[k].Result;
            bool f2 = second.Rows[k].Result;

            if (f1 != f2)
                return new EquivalenceResult(
                    AreEquivalent: false,
                    CounterwordIndex: k,
                    CounterwordValues: first.Rows[k].ToDictionary(),
                    ValueOnFirst: f1,
                    ValueOnSecond: f2
                );
        }

        return new EquivalenceResult(
            AreEquivalent: true,
            CounterwordIndex: null,
            CounterwordValues: null,
            ValueOnFirst: null,
            ValueOnSecond: null
        );
    }
}
