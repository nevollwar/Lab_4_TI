using WpEngine.Core.BooleanLogic.Evaluator;
using WpEngine.Core.BooleanLogic.Lexer;

namespace WpEngine.Core.BooleanLogic.TruthTable;

/// <summary>
/// Строит таблицу истинности двумя способами (ЛР-4):
///   1. По номеру функции и числу переменных.
///   2. По RPN-представлению формулы.
///
/// Нумерация наборов: набор k задаётся двоичной записью числа k,
/// где x1 — старший бит (MSB), xN — младший (LSB).
/// Значение функции на наборе k — бит k номера функции.
/// </summary>
public sealed class TruthTableBuilder
{
    internal const int MinVariables = 1;
    internal const int MaxVariables = 20;

    private readonly FormulaEvaluator _evaluator = new();

    // ── По номеру функции ────────────────────────────────────────────────────

    /// <summary>
    /// Строит таблицу истинности для функции с номером <paramref name="functionNumber"/>
    /// от <paramref name="variableCount"/> переменных.
    /// </summary>
    public TruthTableResult BuildFromNumber(int variableCount, long functionNumber)
    {
        ValidateVariableCount(variableCount);
        int rowCount = 1 << variableCount;
        ValidateFunctionNumber(functionNumber, rowCount);

        var variables = MakeVariableNames(variableCount);
        var rows = new List<TruthTableRow>(rowCount);

        for (int k = 0; k < rowCount; k++)
        {
            bool[] vals   = RowValues(k, variableCount);
            bool   result = k < 63 && ((functionNumber >> k) & 1L) == 1L;
            rows.Add(new TruthTableRow(k, variables, vals, result));
        }

        return new TruthTableResult(variables, rows);
    }

    // ── По формуле (RPN) ─────────────────────────────────────────────────────

    /// <summary>
    /// Строит таблицу истинности по RPN-токенам формулы.
    /// Переменные сортируются лексикографически.
    /// </summary>
    public TruthTableResult BuildFromFormula(List<BoolToken> rpnTokens, int maxVariables = MaxVariables)
    {
        ArgumentNullException.ThrowIfNull(rpnTokens);

        var variables = rpnTokens
            .Where(t => t.Type == BoolTokenType.Variable)
            .Select(t => t.Value)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(v => v, StringComparer.Ordinal)
            .ToList();

        int n        = variables.Count;
        ValidateVariableCount(n);
        if (n > maxVariables)
            throw new ArgumentOutOfRangeException(nameof(rpnTokens),
                $"В формуле {n} переменных. Для этого расчёта допустимо не более {maxVariables}.");

        int rowCount = 1 << n;

        var rows = new List<TruthTableRow>(rowCount);

        for (int k = 0; k < rowCount; k++)
        {
            bool[] vals = RowValues(k, n);
            var dict    = new Dictionary<string, bool>(n);
            for (int i = 0; i < n; i++)
                dict[variables[i]] = vals[i];

            bool result = _evaluator.Evaluate(rpnTokens, dict);
            rows.Add(new TruthTableRow(k, variables, vals, result));
        }

        return new TruthTableResult(variables, rows);
    }

    // ── Статические утилиты (используются в BooleanFunctionService) ──────────

    /// <summary>
    /// Значения переменных для строки с номером k при N переменных.
    /// x1 — старший бит (MSB), xN — младший (LSB).
    /// </summary>
    public static bool[] RowValues(int k, int variableCount)
    {
        var vals = new bool[variableCount];
        for (int bit = 0; bit < variableCount; bit++)
            vals[bit] = ((k >> (variableCount - 1 - bit)) & 1) == 1;
        return vals;
    }

    /// <summary>Генерирует имена x1, x2, ..., xN.</summary>
    public static List<string> MakeVariableNames(int n) =>
        Enumerable.Range(1, n).Select(i => $"x{i}").ToList();

    // ── Валидация ────────────────────────────────────────────────────────────

    private static void ValidateVariableCount(int n)
    {
        if (n is < MinVariables or > MaxVariables)
            throw new ArgumentOutOfRangeException(nameof(n),
                $"Число переменных должно быть от {MinVariables} до {MaxVariables}, получено {n}.");
    }

    internal static long GetMaxFunctionNumber(int variableCount)
    {
        ValidateVariableCount(variableCount);
        return MaxNumberForRows(1 << variableCount);
    }

    private static long MaxNumberForRows(int rowCount) =>
        rowCount >= 64 ? long.MaxValue : (1L << rowCount) - 1;

    private static void ValidateFunctionNumber(long num, int rowCount)
    {
        long maxNum = MaxNumberForRows(rowCount);
        if (num < 0 || num > maxNum)
            throw new ArgumentOutOfRangeException(nameof(num),
                $"Номер функции {num} выходит за диапазон [0, {maxNum}] для {rowCount} строк.");
    }
}
