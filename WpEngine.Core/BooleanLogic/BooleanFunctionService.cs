using WpEngine.Core.BooleanLogic.DnfKnf;
using WpEngine.Core.BooleanLogic.Equivalence;
using WpEngine.Core.BooleanLogic.Evaluator;
using WpEngine.Core.BooleanLogic.Lexer;
using WpEngine.Core.BooleanLogic.Parser;
using WpEngine.Core.BooleanLogic.TruthTable;

namespace WpEngine.Core.BooleanLogic;

/// <summary>
/// Фасад ЛР-4. Объединяет лексер, парсер, построитель таблиц,
/// ДНФ/КНФ и проверку эквивалентности.
/// ViewModel обращается только к этому классу.
/// </summary>
public sealed class BooleanFunctionService
{
    public const int MinVariables = TruthTableBuilder.MinVariables;
    public const int MaxVariables = TruthTableBuilder.MaxVariables;

    public static long GetMaxFunctionNumber(int variableCount) =>
        TruthTableBuilder.GetMaxFunctionNumber(variableCount);

    private readonly BooleanLexer       _lexer   = new();
    private readonly RpnParser          _parser  = new();
    private readonly TruthTableBuilder  _builder = new();
    private readonly DnfKnfBuilder      _dnfKnf  = new();
    private readonly EquivalenceChecker _checker = new();

    // ── По номеру функции ────────────────────────────────────────────────────

    /// <summary>
    /// Строит таблицу истинности, ДНФ и КНФ для функции с заданным номером.
    /// </summary>
    public (TruthTableResult Table, DnfKnfResult DnfKnf) ComputeFromNumber(
        int variableCount, long functionNumber)
    {
        var table  = _builder.BuildFromNumber(variableCount, functionNumber);
        var dnfKnf = _dnfKnf.Build(table);
        return (table, dnfKnf);
    }

    // ── По формуле ───────────────────────────────────────────────────────────

    /// <summary>
    /// Лексирует, парсит и вычисляет таблицу истинности по текстовой формуле.
    /// </summary>
    /// <exception cref="FormatException">При синтаксической ошибке.</exception>
    public FormulaComputeResult ComputeFromFormula(string formula, int maxVariables = MaxVariables)
    {
        List<BoolToken> tokens = _lexer.Tokenize(formula);
        List<BoolToken> rpn    = _parser.ToRpn(tokens);
        TruthTableResult table  = _builder.BuildFromFormula(rpn, maxVariables);
        DnfKnfResult     dnfKnf = _dnfKnf.Build(table);

        return new FormulaComputeResult(tokens, rpn, table, dnfKnf);
    }

    // ── Эквивалентность ──────────────────────────────────────────────────────

    /// <summary>
    /// Проверяет эквивалентность двух формул.
    /// Переменные обеих формул объединяются и сортируются.
    /// </summary>
    public EquivalenceResult CheckEquivalence(string formula1, string formula2, int maxVariables = MaxVariables)
    {
        List<BoolToken> rpn1 = _parser.ToRpn(_lexer.Tokenize(formula1));
        List<BoolToken> rpn2 = _parser.ToRpn(_lexer.Tokenize(formula2));

        var vars = rpn1.Concat(rpn2)
            .Where(t => t.Type == BoolTokenType.Variable)
            .Select(t => t.Value)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(v => v, StringComparer.Ordinal)
            .ToList();

        if (vars.Count > maxVariables)
            throw new ArgumentOutOfRangeException(nameof(formula2),
                $"В двух правилах {vars.Count} разных признаков. Для сравнения допустимо не более {maxVariables}.");

        TruthTableResult t1 = BuildWithVariables(rpn1, vars);
        TruthTableResult t2 = BuildWithVariables(rpn2, vars);

        return _checker.Check(t1, t2);
    }

    /// <summary>Проверяет эквивалентность функции по номеру и формулы.</summary>
    public EquivalenceResult CheckEquivalenceNumberFormula(
        int variableCount, long functionNumber, string formula)
    {
        TruthTableResult t1 = _builder.BuildFromNumber(variableCount, functionNumber);

        List<BoolToken> rpn2 = _parser.ToRpn(_lexer.Tokenize(formula));
        var vars = TruthTableBuilder.MakeVariableNames(variableCount);
        TruthTableResult t2 = BuildWithVariables(rpn2, vars);

        return _checker.Check(t1, t2);
    }

    /// <summary>Проверяет эквивалентность двух функций по номеру.</summary>
    public EquivalenceResult CheckEquivalenceNumbers(
        int variableCount, long functionNumber1, long functionNumber2)
    {
        TruthTableResult t1 = _builder.BuildFromNumber(variableCount, functionNumber1);
        TruthTableResult t2 = _builder.BuildFromNumber(variableCount, functionNumber2);
        return _checker.Check(t1, t2);
    }

    // ── Вспомогательное ─────────────────────────────────────────────────────

    private TruthTableResult BuildWithVariables(List<BoolToken> rpn, List<string> variables)
    {
        int n        = variables.Count;
        int rowCount = 1 << n;
        var evaluator = new FormulaEvaluator();
        var rows      = new List<TruthTableRow>(rowCount);

        for (int k = 0; k < rowCount; k++)
        {
            bool[] vals = TruthTableBuilder.RowValues(k, n);
            var dict    = new Dictionary<string, bool>(n);
            for (int i = 0; i < n; i++)
                dict[variables[i]] = vals[i];

            bool result = evaluator.Evaluate(rpn, dict);
            rows.Add(new TruthTableRow(k, variables, vals, result));
        }

        return new TruthTableResult(variables, rows);
    }
}
