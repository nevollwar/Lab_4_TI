using WpEngine.Core.BooleanLogic;
using WpEngine.Core.BooleanLogic.Equivalence;

namespace WpEngine.UI.ViewModels.StoryLab4;

public enum RuleInputMode { Formula, Number }

public sealed record RuleInput(
    RuleInputMode Mode,
    string Formula = "",
    int VariableCount = 3,
    long FunctionNumber = 0);

public sealed record RuleComparisonResult(
    bool AreEquivalent,
    string Message,
    string? CounterwordText,
    string? ErrorMessage);

public sealed class RuleComparisonService
{
    private readonly BooleanFunctionService _service = new();

    public RuleComparisonResult Compare(RuleInput first, RuleInput second)
    {
        try
        {
            EquivalenceResult result;

            if (first.Mode == RuleInputMode.Number && second.Mode == RuleInputMode.Number)
            {
                if (first.VariableCount != second.VariableCount)
                    return Error($"Правила заданы на разном числе признаков: {first.VariableCount} и {second.VariableCount}. Сверка невозможна.");
                result = _service.CheckEquivalenceNumbers(first.VariableCount, first.FunctionNumber, second.FunctionNumber);
            }
            else if (first.Mode == RuleInputMode.Number && second.Mode == RuleInputMode.Formula)
            {
                result = _service.CheckEquivalenceNumberFormula(first.VariableCount, first.FunctionNumber, second.Formula);
            }
            else if (first.Mode == RuleInputMode.Formula && second.Mode == RuleInputMode.Number)
            {
                result = _service.CheckEquivalenceNumberFormula(second.VariableCount, second.FunctionNumber, first.Formula);
            }
            else
            {
                result = _service.CheckEquivalence(first.Formula, second.Formula);
            }

            if (result.AreEquivalent)
            {
                return new RuleComparisonResult(
                    AreEquivalent: true,
                    Message: "Правила эквивалентны — решение банка не изменится.",
                    CounterwordText: null,
                    ErrorMessage: null);
            }

            string counterword = result.CounterwordValues is null
                ? "контр-слово не определено"
                : string.Join(", ", result.CounterwordValues.Select(kv => $"{kv.Key}={(kv.Value ? 1 : 0)}"));

            return new RuleComparisonResult(
                AreEquivalent: false,
                Message: "Правила расходятся — решение банка изменится.",
                CounterwordText: $"Набор #{result.CounterwordIndex}: ({counterword}) → старое={FormatBit(result.ValueOnFirst)}, новое={FormatBit(result.ValueOnSecond)}",
                ErrorMessage: null);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or ArgumentOutOfRangeException)
        {
            return Error(ex.Message);
        }
    }

    private static RuleComparisonResult Error(string message) =>
        new(false, "Ошибка сверки.", null, message);

    private static string FormatBit(bool? value) => value == true ? "1" : "0";
}