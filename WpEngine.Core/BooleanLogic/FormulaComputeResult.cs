using WpEngine.Core.BooleanLogic.DnfKnf;
using WpEngine.Core.BooleanLogic.Lexer;
using WpEngine.Core.BooleanLogic.TruthTable;

namespace WpEngine.Core.BooleanLogic;

/// <summary>
/// Агрегированный результат разбора и вычисления формулы (ЛР-4).
/// </summary>
/// <param name="Tokens">Поток лексем после лексического анализа.</param>
/// <param name="RpnTokens">Токены в обратной польской записи.</param>
/// <param name="Table">Таблица истинности.</param>
/// <param name="DnfKnf">ДНФ и КНФ с метриками стоимости.</param>
public record FormulaComputeResult(
    List<BoolToken> Tokens,
    List<BoolToken> RpnTokens,
    TruthTableResult Table,
    DnfKnfResult DnfKnf
);
