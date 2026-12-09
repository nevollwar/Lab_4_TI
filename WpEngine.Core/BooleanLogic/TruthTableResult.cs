namespace WpEngine.Core.BooleanLogic.TruthTable;

/// <summary>
/// Полная таблица истинности булевой функции (ЛР-4).
/// </summary>
/// <param name="Variables">Упорядоченный список имён переменных.</param>
/// <param name="Rows">Строки таблицы (всего 2^N строк).</param>
public record TruthTableResult(
    IReadOnlyList<string> Variables,
    IReadOnlyList<TruthTableRow> Rows
)
{
    /// <summary>Число переменных.</summary>
    public int VariableCount => Variables.Count;

    /// <summary>Число наборов (2^N).</summary>
    public int RowCount => Rows.Count;

    /// <summary>Столбец значений функции как массив битов (индекс = номер набора).</summary>
    public bool[] GetFunctionColumn() => Rows.Select(r => r.Result).ToArray();

    /// <summary>
    /// Вычисляет порядковый номер функции: двоичная запись = столбец значений,
    /// строка 0 — младший бит (LSB).
    /// </summary>
    public long FunctionNumber()
    {
        long num = 0;
        for (int i = 0; i < Rows.Count; i++)
            if (Rows[i].Result)
                num |= 1L << i;
        return num;
    }
}
