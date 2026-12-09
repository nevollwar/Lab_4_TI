using WpEngine.Core.BooleanLogic.DnfKnf;
using WpEngine.Core.BooleanLogic.TruthTable;

namespace WpEngine.Tests;

// Тестирование синтеза СДНФ, СКНФ и подсчёта сложности формул
public class DnfKnfBuilderTests
{
    private readonly DnfKnfBuilder _builder = new();
    private readonly TruthTableBuilder _tableBuilder = new();

    [Fact]
    public void Build_Preset1Number11_GeneratesCorrectClausesAndCost()
    {
        // Функция №11 (3 переменные): 3 единицы и 5 нулей
        var table = _tableBuilder.BuildFromNumber(variableCount: 3, functionNumber: 11);
        var result = _builder.Build(table);

        Assert.False(result.IsTautology);
        Assert.False(result.IsContradiction);

        // В СДНФ 3 конъюнкта по 3 литерала
        Assert.Equal(3, result.DnfCost.Clauses);
        Assert.Equal(9, result.DnfCost.Literals);

        // В СКНФ 5 дизъюнктов по 3 литерала
        Assert.Equal(5, result.KnfCost.Clauses);
        Assert.Equal(15, result.KnfCost.Literals);

        // Проверяем наличие минтермов для наборов 000, 001 и 011
        Assert.Contains("!x1 & !x2 & !x3", result.Dnf);
        Assert.Contains("!x1 & !x2 & x3", result.Dnf);
        Assert.Contains("!x1 & x2 & x3", result.Dnf);

        // Проверяем наличие макстерма для набора 010 (x2 инвертируется в дизъюнкте)
        Assert.Contains("x1 | !x2 | x3", result.Knf);
    }

    [Fact]
    public void Build_Tautology_ProducesConstantOneForKnf()
    {
        // Тождественная единица: СДНФ полная, СКНФ схлопывается в 1
        var table = _tableBuilder.BuildFromNumber(variableCount: 2, functionNumber: 15);
        var result = _builder.Build(table);

        Assert.True(result.IsTautology);
        Assert.False(result.IsContradiction);
        Assert.Equal("1", result.Knf);
        Assert.Equal(0, result.KnfCost.Clauses);
        Assert.Equal(0, result.KnfCost.Literals);
    }

    [Fact]
    public void Build_Contradiction_ProducesConstantZeroForDnf()
    {
        // Тождественный ноль: СКНФ полная, СДНФ схлопывается в 0
        var table = _tableBuilder.BuildFromNumber(variableCount: 2, functionNumber: 0);
        var result = _builder.Build(table);

        Assert.True(result.IsContradiction);
        Assert.False(result.IsTautology);
        Assert.Equal("0", result.Dnf);
        Assert.Equal(0, result.DnfCost.Clauses);
        Assert.Equal(0, result.DnfCost.Literals);
    }

    [Fact]
    public void Build_NullTable_ThrowsArgumentNullException()
    {
        // Защита от передачи нулевой таблицы
        Assert.Throws<ArgumentNullException>(() => _builder.Build(null!));
    }
}