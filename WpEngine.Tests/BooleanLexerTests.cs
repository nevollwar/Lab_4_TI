using WpEngine.Core.BooleanLogic.Lexer;

namespace WpEngine.Tests;

// Тестирование лексического анализатора формул булевой логики
public class BooleanLexerTests
{
    private readonly BooleanLexer _lexer = new();

    [Fact]
    public void Tokenize_NullInput_ThrowsException()
    {
        // Проверка защиты от передачи null
        Assert.Throws<ArgumentNullException>(() => _lexer.Tokenize(null!));
    }

    [Fact]
    public void Tokenize_EmptyAndWhitespace_ReturnsEmptyList()
    {
        // Пустая строка или пробелы не должны порождать токены
        Assert.Empty(_lexer.Tokenize(""));
        Assert.Empty(_lexer.Tokenize("   \t \r\n "));
    }

    [Theory]
    [InlineData("x1", BoolTokenType.Variable, "x1")]
    [InlineData("p", BoolTokenType.Variable, "p")]
    [InlineData("flag_1", BoolTokenType.Variable, "flag_1")]
    [InlineData("!", BoolTokenType.Not, "!")]
    [InlineData("not", BoolTokenType.Not, "not")]
    [InlineData("NOT", BoolTokenType.Not, "NOT")]
    [InlineData("&", BoolTokenType.And, "&")]
    [InlineData("and", BoolTokenType.And, "and")]
    [InlineData("|", BoolTokenType.Or, "|")]
    [InlineData("or", BoolTokenType.Or, "or")]
    [InlineData("^", BoolTokenType.Xor, "^")]
    [InlineData("->", BoolTokenType.Implies, "->")]
    [InlineData("=", BoolTokenType.Equiv, "=")]
    [InlineData("(", BoolTokenType.LParen, "(")]
    [InlineData(")", BoolTokenType.RParen, ")")]
    public void Tokenize_SingleTokens_IdentifiesCorrectType(string input, BoolTokenType expectedType, string expectedValue)
    {
        // Проверка распознавания всех базовых операций и переменных
        var tokens = _lexer.Tokenize(input);

        Assert.Single(tokens);
        Assert.Equal(expectedType, tokens[0].Type);
        Assert.Equal(expectedValue, tokens[0].Value);
        Assert.Equal(0, tokens[0].Position);
    }

    [Fact]
    public void Tokenize_ComplexExpression_PreservesOrderAndOffsets()
    {
        const string formula = "(p | q) -> !r";
        var tokens = _lexer.Tokenize(formula);

        Assert.Equal(8, tokens.Count); // Было 7, правильное число — 8
        Assert.Equal(BoolTokenType.LParen, tokens[0].Type);
        Assert.Equal("p", tokens[1].Value);
        Assert.Equal(BoolTokenType.Or, tokens[2].Type);
        Assert.Equal("q", tokens[3].Value);
        Assert.Equal(BoolTokenType.RParen, tokens[4].Type);
        Assert.Equal(BoolTokenType.Implies, tokens[5].Type);
        Assert.Equal(BoolTokenType.Not, tokens[6].Type);
        Assert.Equal("r", tokens[7].Value);
        Assert.Equal(11, tokens[6].Position);
    }

    [Fact]
    public void Tokenize_UnknownCharacter_ThrowsFormatExceptionWithPosition()
    {
        // Неизвестный символ должен прерывать разбор с указанием позиции
        var ex = Assert.Throws<FormatException>(() => _lexer.Tokenize("x1 & @"));
        Assert.Contains("@", ex.Message);
    }
}