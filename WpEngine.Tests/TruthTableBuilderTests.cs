using WpEngine.Core.BooleanLogic.Lexer;
using WpEngine.Core.BooleanLogic.Parser;
using WpEngine.Core.BooleanLogic.TruthTable;

namespace WpEngine.Tests;

// Тестирование построения таблицы истинности по номеру и по формуле
public class TruthTableBuilderTests
{
    private readonly TruthTableBuilder _builder = new();
    private readonly BooleanLexer _lexer = new();
    private readonly RpnParser _parser = new();

    [Fact]
    public void BuildFromNumber_Preset1Number11_MatchesLabSpecification()
    {
        // Число 11 (двоичное 00001011): единицы должны быть строго на строках 0, 1 и 3
        var table = _builder.BuildFromNumber(variableCount: 3, functionNumber: 11);

        Assert.Equal(3, table.VariableCount);
        Assert.Equal(8, table.RowCount);
        Assert.Equal(new[] { "x1", "x2", "x3" }, table.Variables);

        Assert.True(table.Rows[0].Result);  // 000
        Assert.True(table.Rows[1].Result);  // 001
        Assert.False(table.Rows[2].Result); // 010
        Assert.True(table.Rows[3].Result);  // 011
        Assert.False(table.Rows[4].Result); // 100
        Assert.False(table.Rows[5].Result); // 101
        Assert.False(table.Rows[6].Result); // 110
        Assert.False(table.Rows[7].Result); // 111

        Assert.Equal(11, table.FunctionNumber());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(21)]
    public void BuildFromNumber_InvalidVariableCount_ThrowsOutOfRange(int count)
    {
        // Число переменных должно быть в диапазоне от 1 до 20
        Assert.Throws<ArgumentOutOfRangeException>(() => _builder.BuildFromNumber(count, 0));
    }

    [Fact]
    public void BuildFromNumber_NegativeOrExceededNumber_ThrowsOutOfRange()
    {
        // Номер функции не может быть отрицательным или превышать 2^(2^n) - 1
        Assert.Throws<ArgumentOutOfRangeException>(() => _builder.BuildFromNumber(2, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => _builder.BuildFromNumber(2, 16));
    }

    [Fact]
    public void BuildFromFormula_Conjunction_EvaluatesCorrectly()
    {
        // Проверка логического И: истина только на наборе, где все переменные равны 1
        var tokens = _lexer.Tokenize("x1 & x2");
        var rpn = _parser.ToRpn(tokens);
        var table = _builder.BuildFromFormula(rpn);

        Assert.Equal(4, table.RowCount);
        Assert.False(table.Rows[0].Result);
        Assert.False(table.Rows[1].Result);
        Assert.False(table.Rows[2].Result);
        Assert.True(table.Rows[3].Result);
    }

    [Fact]
    public void BuildFromFormula_Implication_EvaluatesCorrectly()
    {
        // Импликация x1 -> x2 ложна только при x1=1 и x2=0
        var tokens = _lexer.Tokenize("x1 -> x2");
        var rpn = _parser.ToRpn(tokens);
        var table = _builder.BuildFromFormula(rpn);

        Assert.True(table.Rows[0].Result);  // 0 -> 0 = 1
        Assert.True(table.Rows[1].Result);  // 0 -> 1 = 1
        Assert.False(table.Rows[2].Result); // 1 -> 0 = 0
        Assert.True(table.Rows[3].Result);  // 1 -> 1 = 1
    }

    [Fact]
    public void BuildFromFormula_XorAndEquivalence_EvaluatesCorrectly()
    {
        // XOR истинен при несовпадении, эквивалентность — при равенстве
        var rpnXor = _parser.ToRpn(_lexer.Tokenize("a ^ b"));
        var tableXor = _builder.BuildFromFormula(rpnXor);
        Assert.False(tableXor.Rows[0].Result);
        Assert.True(tableXor.Rows[1].Result);
        Assert.True(tableXor.Rows[2].Result);
        Assert.False(tableXor.Rows[3].Result);

        var rpnEq = _parser.ToRpn(_lexer.Tokenize("a = b"));
        var tableEq = _builder.BuildFromFormula(rpnEq);
        Assert.True(tableEq.Rows[0].Result);
        Assert.False(tableEq.Rows[1].Result);
        Assert.False(tableEq.Rows[2].Result);
        Assert.True(tableEq.Rows[3].Result);
    }

    [Fact]
    public void TruthTableRow_FormattingAndDictionary_WorkCorrectly()
    {
        // Проверка вспомогательных методов строки таблицы
        var row = new TruthTableRow(1, new[] { "a", "b" }, new[] { false, true }, true);
        var dict = row.ToDictionary();

        Assert.False(dict["a"]);
        Assert.True(dict["b"]);
        Assert.Contains("0 1 | 1", row.ToString());
    }
}