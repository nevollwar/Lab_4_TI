using WpEngine.Core.BooleanLogic.Equivalence;
using WpEngine.Core.BooleanLogic.Lexer;
using WpEngine.Core.BooleanLogic.Parser;
using WpEngine.Core.BooleanLogic.TruthTable;

namespace WpEngine.Tests;

// Тестирование проверки эквивалентности и формирования контр-примеров
public class EquivalenceCheckerTests
{
    private readonly EquivalenceChecker _checker = new();
    private readonly TruthTableBuilder _tableBuilder = new();
    private readonly BooleanLexer _lexer = new();
    private readonly RpnParser _parser = new();

    [Fact]
    public void Check_EquivalentFormulas_ReturnsSuccessWithoutCounterword()
    {
        // Классический закон разворачивания импликации: x1 -> x2 эквивалентно !x1 | x2
        var t1 = _tableBuilder.BuildFromFormula(_parser.ToRpn(_lexer.Tokenize("x1 -> x2")));
        var t2 = _tableBuilder.BuildFromFormula(_parser.ToRpn(_lexer.Tokenize("!x1 | x2")));

        var result = _checker.Check(t1, t2);

        Assert.True(result.AreEquivalent);
        Assert.Null(result.CounterwordIndex);
        Assert.Null(result.CounterwordValues);
        Assert.Contains("Контр-слова нет", result.CounterwordText());
    }

    [Fact]
    public void Check_NonEquivalentFormulas_FindsFirstDistinguishingSet()
    {
        // Сравнение p | q и p & q. Первое расхождение на наборе (p=0, q=1)
        var t1 = _tableBuilder.BuildFromFormula(_parser.ToRpn(_lexer.Tokenize("p | q")));
        var t2 = _tableBuilder.BuildFromFormula(_parser.ToRpn(_lexer.Tokenize("p & q")));

        var result = _checker.Check(t1, t2);

        Assert.False(result.AreEquivalent);
        Assert.Equal(1, result.CounterwordIndex);
        Assert.NotNull(result.CounterwordValues);
        Assert.False(result.CounterwordValues!["p"]);
        Assert.True(result.CounterwordValues!["q"]);
        Assert.True(result.ValueOnFirst);
        Assert.False(result.ValueOnSecond);

        var report = result.CounterwordText();
        Assert.Contains("Набор #1", report);
        Assert.Contains("p=0", report);
        Assert.Contains("q=1", report);
    }

    [Fact]
    public void Check_MismatchedRowCounts_ThrowsArgumentException()
    {
        // Нельзя сравнивать таблицы с разным количеством строк
        var t1 = _tableBuilder.BuildFromNumber(1, 0);
        var t2 = _tableBuilder.BuildFromNumber(2, 0);

        Assert.Throws<ArgumentException>(() => _checker.Check(t1, t2));
    }

    [Fact]
    public void Check_MismatchedVariables_ThrowsArgumentException()
    {
        // Таблицы должны быть построены на одном и том же наборе переменных
        var t1 = _tableBuilder.BuildFromFormula(_parser.ToRpn(_lexer.Tokenize("a & b")));
        var t2 = _tableBuilder.BuildFromFormula(_parser.ToRpn(_lexer.Tokenize("x & y")));

        Assert.Throws<ArgumentException>(() => _checker.Check(t1, t2));
    }
}