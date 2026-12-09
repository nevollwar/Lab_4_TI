using WpEngine.Core.BooleanLogic;
using WpEngine.Core.BooleanLogic.Presets;

namespace WpEngine.Tests;

// Тестирование фасада BooleanFunctionService и обязательных сценариев
public class BooleanFunctionServiceTests
{
    private readonly BooleanFunctionService _service = new();
    private readonly BooleanPresets _presets = new();

    [Fact]
    public void ComputeFromFormula_ValidInput_ReturnsFullStructure()
    {
        // Комплексный расчёт: токенизация, RPN, таблица и формы
        var result = _service.ComputeFromFormula("(p | q) -> r");

        Assert.NotEmpty(result.Tokens);
        Assert.NotEmpty(result.RpnTokens);
        Assert.Equal(3, result.Table.VariableCount);
        Assert.Equal(8, result.Table.RowCount);
        Assert.NotEmpty(result.DnfKnf.Dnf);
        Assert.NotEmpty(result.DnfKnf.Knf);
    }

    [Fact]
    public void CheckEquivalence_RuleSimplification_ConfirmsEquivalence()
    {
        // Упрощение банковского правила: (p & q) | (p & !q) тождественно p
        var result = _service.CheckEquivalence("(p & q) | (p & !q)", "p");

        Assert.True(result.AreEquivalent);
        Assert.Null(result.CounterwordIndex);
    }

    [Fact]
    public void CheckEquivalenceNumberFormula_MatchesDnfRepresentation()
    {
        // Сверка функции по номеру и формулы СДНФ
        const string formula = "(!x1 & !x2 & !x3) | (!x1 & !x2 & x3) | (!x1 & x2 & x3)";
        var result = _service.CheckEquivalenceNumberFormula(3, 11, formula);

        Assert.True(result.AreEquivalent);
    }

    [Fact]
    public void CheckEquivalenceNumbers_ComparesDirectly()
    {
        // Сравнение двух номеров функций
        Assert.True(_service.CheckEquivalenceNumbers(3, 11, 11).AreEquivalent);

        var diff = _service.CheckEquivalenceNumbers(3, 11, 10);
        Assert.False(diff.AreEquivalent);
        Assert.Equal(0, diff.CounterwordIndex);
    }

    [Fact]
    public void Presets_VerifyMandatoryPresets()
    {
        // Пресет 1: N=3, номер 11
        var p1 = _presets.Preset1_FunctionByNumber();
        Assert.Equal(8, p1.Table.RowCount);
        Assert.Equal(3, p1.DnfKnf.DnfCost.Clauses);

        // Пресет 2: Импликация x1 -> x2
        var p2 = _presets.Preset2_Implication();
        Assert.Equal("x1 -> x2", p2.Formula);
        Assert.False(p2.Table.Rows[2].Result);

        // Пресет 3: Эквивалентность
        var p3 = _presets.Preset3_Equivalence();
        Assert.NotNull(p3.Equivalence);
        Assert.True(p3.Equivalence!.AreEquivalent);

        // Проверка списка всех пресетов
        Assert.Equal(3, _presets.All().Count);
    }
}