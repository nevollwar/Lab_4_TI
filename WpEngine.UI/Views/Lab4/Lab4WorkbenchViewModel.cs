using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using WpEngine.Core.BooleanLogic;
using WpEngine.Core.BooleanLogic.DnfKnf;
using WpEngine.Core.BooleanLogic.TruthTable;
using WpEngine.UI.Integration;
using WpEngine.UI.ViewModels;

namespace WpEngine.UI.Views.Lab4;

public sealed class TruthTableDisplayRow
{
    public int Index { get; init; }
    public required IReadOnlyList<string> Values { get; init; }
    public string Result { get; init; } = "";
}

public sealed class FunctionResultViewModel : ViewModelBase
{
    private string _copyDnfStatus = "";
    private string _copyKnfStatus = "";

    public string Summary { get; }
    public string Dnf { get; }
    public string Knf { get; }
    public string DnfCost { get; }
    public string KnfCost { get; }
    public IReadOnlyList<string> Variables { get; }
    public ObservableCollection<TruthTableDisplayRow> Rows { get; }
    public ICommand CopyDnfCommand { get; }
    public ICommand CopyKnfCommand { get; }
    public string CopyDnfStatus { get => _copyDnfStatus; private set => SetProperty(ref _copyDnfStatus, value); }
    public string CopyKnfStatus { get => _copyKnfStatus; private set => SetProperty(ref _copyKnfStatus, value); }

    public FunctionResultViewModel(TruthTableResult table, DnfKnfResult dnfKnf, string summary)
    {
        Summary = summary;
        Dnf = dnfKnf.Dnf;
        Knf = dnfKnf.Knf;
        DnfCost = $"Литералов: {dnfKnf.DnfCost.Literals}, конъюнктов: {dnfKnf.DnfCost.Clauses}";
        KnfCost = $"Литералов: {dnfKnf.KnfCost.Literals}, дизъюнктов: {dnfKnf.KnfCost.Clauses}";
        Variables = table.Variables;
        Rows = new ObservableCollection<TruthTableDisplayRow>(table.Rows.Select(row => new TruthTableDisplayRow
        {
            Index = row.RowIndex,
            Values = row.Values.Select(value => value ? "1" : "0").ToArray(),
            Result = row.Result ? "1" : "0"
        }));
        CopyDnfCommand = new RelayCommand(() =>
        {
            CopyKnfStatus = "";
            CopyDnfStatus = CopyFormula(Dnf, "ДНФ");
        });
        CopyKnfCommand = new RelayCommand(() =>
        {
            CopyDnfStatus = "";
            CopyKnfStatus = CopyFormula(Knf, "КНФ");
        });
    }

    private static string CopyFormula(string formula, string name)
    {
        try
        {
            Clipboard.SetText(formula);
            return $"{name} скопирована";
        }
        catch (ExternalException)
        {
            return "Не удалось скопировать. Попробуйте ещё раз.";
        }
    }
}

public sealed class Lab4WorkbenchViewModel : ViewModelBase
{
    private const int DisplayVariableLimit = 8;

    private readonly BooleanFunctionService _service = new();
    private string _variableCountInput = "3";
    private string _functionNumberInput = "11";
    private string _formulaInput = "x1 -> x2";
    private string _errorMessage = "";
    private string _expandedFormula = "";
    private FunctionResultViewModel? _result;
    private int _selectedTabIndex;

    public string VariableCountInput
    {
        get => _variableCountInput;
        set
        {
            if (SetProperty(ref _variableCountInput, value))
            {
                OnPropertyChanged(nameof(NumberRange));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string FunctionNumberInput
    {
        get => _functionNumberInput;
        set
        {
            if (SetProperty(ref _functionNumberInput, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    public string NumberRange => MaxFunctionNumber switch
    {
        long.MaxValue => "Номер от 0 до 2⁶³ − 1. Верхняя граница задана 64-битным форматом.",
        long max => $"Допустимый номер: от 0 до {max:N0}.",
        _ => $"Введите от {BooleanFunctionService.MinVariables} до {DisplayVariableLimit} переменных."
    };

    public string DisplayLimitHint =>
        $"До {DisplayVariableLimit} переменных ({1 << DisplayVariableLimit} строк).";

    private long? MaxFunctionNumber => TryGetVariableCount(out int variables)
        ? BooleanFunctionService.GetMaxFunctionNumber(variables)
        : null;
    public string FormulaInput { get => _formulaInput; set => SetProperty(ref _formulaInput, value); }
    public string ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }
    public string ExpandedFormula { get => _expandedFormula; private set => SetProperty(ref _expandedFormula, value); }
    public FunctionResultViewModel? Result { get => _result; private set => SetProperty(ref _result, value); }
    public int SelectedTabIndex { get => _selectedTabIndex; set => SetProperty(ref _selectedTabIndex, value); }

    public ICommand ComputeNumberCommand { get; }
    public ICommand StepVariablesCommand { get; }
    public ICommand StepNumberCommand { get; }
    public ICommand ComputeFormulaCommand { get; }
    public ICommand NumberPresetCommand { get; }
    public ICommand FormulaPresetCommand { get; }

    public Lab4WorkbenchViewModel()
    {
        ComputeNumberCommand = new RelayCommand(ComputeNumber);
        StepVariablesCommand = new RelayCommand(
            direction => VariableCountInput = Step(VariableCountInput, BooleanFunctionService.MinVariables, DisplayVariableLimit, direction),
            direction => CanStep(VariableCountInput, BooleanFunctionService.MinVariables, DisplayVariableLimit, direction));
        StepNumberCommand = new RelayCommand(
            direction =>
            {
                if (MaxFunctionNumber is long max)
                    FunctionNumberInput = Step(FunctionNumberInput, 0, max, direction);
            },
            direction => MaxFunctionNumber is long max && CanStep(FunctionNumberInput, 0, max, direction));
        ComputeFormulaCommand = new RelayCommand(ComputeFormula);
        NumberPresetCommand = new RelayCommand(() => { VariableCountInput = "3"; FunctionNumberInput = "11"; ComputeNumber(); });
        FormulaPresetCommand = new RelayCommand(() => { FormulaInput = "x1 -> x2"; ComputeFormula(); });
        ComputeNumber();
    }

    private void ComputeNumber()
    {
        ClearErrors();
        if (!TryGetVariableCount(out int variables))
        {
            ErrorMessage = $"Введите от {BooleanFunctionService.MinVariables} до {DisplayVariableLimit} переменных.";
            Result = null;
            return;
        }
        if (!long.TryParse(FunctionNumberInput, out long number) || number < 0)
        {
            ErrorMessage = "Номер функции должен быть неотрицательным целым числом.";
            Result = null;
            return;
        }
        try
        {
            var (table, forms) = _service.ComputeFromNumber(variables, number);
            Result = new FunctionResultViewModel(table, forms, $"Номер функции: {number}. Наборов: {table.RowCount}.");
        }
        catch (ArgumentOutOfRangeException ex) { ErrorMessage = ex.Message; Result = null; }
    }

    private bool TryGetVariableCount(out int variables) =>
        int.TryParse(VariableCountInput, out variables) &&
        variables is >= BooleanFunctionService.MinVariables and <= DisplayVariableLimit;

    private static bool CanStep(string input, long min, long max, object? direction) =>
        !long.TryParse(input, out long value) || value < min || value > max ||
        (direction is "+" ? value < max : value > min);

    private static string Step(string input, long min, long max, object? direction)
    {
        if (!long.TryParse(input, out long value))
            value = input.Length == 0 ? min : max;
        else if (value >= min && value <= max)
            value = direction is "+" ? value + (value < max ? 1 : 0) : value - (value > min ? 1 : 0);

        return Math.Clamp(value, min, max).ToString(CultureInfo.InvariantCulture);
    }

    private void ComputeFormula()
    {
        ClearErrors();
        if (string.IsNullOrWhiteSpace(FormulaInput)) { ErrorMessage = "Введите логическую формулу."; Result = null; return; }
        try
        {
            var computed = _service.ComputeFromFormula(FormulaInput, DisplayVariableLimit);
            ExpandedFormula = FormulaInput.Contains("->", StringComparison.Ordinal)
                ? "Развёртывание: A -> B ≡ !A | B"
                : FormulaInput.Contains('^') ? "Развёртывание: A ^ B ≡ (A & !B) | (!A & B)"
                : FormulaInput.Contains('=') ? "Развёртывание: A = B ≡ (!A | B) & (!B | A)"
                : "";
            Result = new FunctionResultViewModel(computed.Table, computed.DnfKnf,
                $"Наборов: {computed.Table.RowCount}. Обратная польская запись: {string.Join(" ", computed.RpnTokens.Select(token => token.Value))}");
        }
        catch (FormatException ex) { ErrorMessage = ex.Message; Result = null; }
        catch (ArgumentException ex) { ErrorMessage = ex.Message; Result = null; }
    }

    private void ClearErrors() { ErrorMessage = ""; ExpandedFormula = ""; }

    public void SelectPreset(string presetKey)
    {
        if (presetKey == Lab4PresetKeys.Number11)
        {
            SelectedTabIndex = 0;
            NumberPresetCommand.Execute(null);
        }
        else if (presetKey is Lab4PresetKeys.AntifraudImplication or Lab4PresetKeys.TariffEquivalence)
        {
            SelectedTabIndex = 1;
            FormulaInput = presetKey == Lab4PresetKeys.AntifraudImplication ? "(p | q) -> r" : "(p & q) | (p & !q)";
            ComputeFormula();
        }
    }
}
