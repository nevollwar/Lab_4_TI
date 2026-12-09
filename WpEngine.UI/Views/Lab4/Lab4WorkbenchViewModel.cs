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
    private const string AntifraudRule = "(p | q) -> r";
    private const string TariffRule = "(p & q) | (p & !q)";
    private const string ConfirmationRule = "x1 -> x2";

    private readonly BooleanFunctionService _service = new();
    private string _variableCountInput = "3";
    private string _functionNumberInput = "11";
    private string _formulaInput = AntifraudRule;
    private string _numberError = "";
    private string _formulaError = "";
    private string _expandedFormula = "";
    private FunctionResultViewModel? _numberResult;
    private FunctionResultViewModel? _formulaResult;
    private string _currentRule = TariffRule;
    private string _proposedRule = "p";
    private string _comparisonContext = "";
    private string _comparisonResult = "";
    private int _selectedTabIndex;

    public string VariableCountInput
    {
        get => _variableCountInput;
        set
        {
            if (SetProperty(ref _variableCountInput, value))
            {
                OnPropertyChanged(nameof(NumberRange));
                OnPropertyChanged(nameof(NumberContext));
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
        $"До {DisplayVariableLimit} признаков ({1 << DisplayVariableLimit} сочетаний).";

    public string NumberContext => TryGetVariableCount(out int variables) && variables == 3
        ? "x1: есть блокировка. x2: запрошено подтверждение. x3: клиент подтвердил операцию. f = 1: операцию можно продолжить."
        : "Порядок признаков задаётся столбцами x1, x2 и далее. Единица в столбце f разрешает продолжить операцию.";

    private long? MaxFunctionNumber => TryGetVariableCount(out int variables)
        ? BooleanFunctionService.GetMaxFunctionNumber(variables)
        : null;
    public string FormulaInput
    {
        get => _formulaInput;
        set
        {
            if (SetProperty(ref _formulaInput, value))
                OnPropertyChanged(nameof(FormulaContext));
        }
    }

    public string FormulaContext => FormulaInput.Trim() switch
    {
        AntifraudRule => "p: сумма больше 5 000 ₽ по данным сверки. q: операция с лимитом или комиссией. r: клиент подтвердил операцию.",
        ConfirmationRule => "x1: операция требует подтверждения. x2: клиент подтвердил операцию.",
        _ => "В формуле каждый признак обозначает условие операции. Например, r может означать, что клиент подтвердил платёж."
    };

    public string NumberError { get => _numberError; private set => SetProperty(ref _numberError, value); }
    public string FormulaError { get => _formulaError; private set => SetProperty(ref _formulaError, value); }
    public string ExpandedFormula { get => _expandedFormula; private set => SetProperty(ref _expandedFormula, value); }
    public FunctionResultViewModel? NumberResult { get => _numberResult; private set => SetProperty(ref _numberResult, value); }
    public FunctionResultViewModel? FormulaResult { get => _formulaResult; private set => SetProperty(ref _formulaResult, value); }
    public string CurrentRule { get => _currentRule; set { if (SetProperty(ref _currentRule, value)) ComparisonResult = ""; } }
    public string ProposedRule { get => _proposedRule; set { if (SetProperty(ref _proposedRule, value)) ComparisonResult = ""; } }
    public string ComparisonContext { get => _comparisonContext; private set => SetProperty(ref _comparisonContext, value); }
    public string ComparisonResult { get => _comparisonResult; private set => SetProperty(ref _comparisonResult, value); }
    public int SelectedTabIndex { get => _selectedTabIndex; set => SetProperty(ref _selectedTabIndex, value); }

    public ICommand ComputeNumberCommand { get; }
    public ICommand StepVariablesCommand { get; }
    public ICommand StepNumberCommand { get; }
    public ICommand ComputeFormulaCommand { get; }
    public ICommand NumberPresetCommand { get; }
    public ICommand FormulaPresetCommand { get; }
    public ICommand AntifraudPresetCommand { get; }
    public ICommand CompareRulesCommand { get; }
    public ICommand ComparisonPresetCommand { get; }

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
        FormulaPresetCommand = new RelayCommand(() => { FormulaInput = ConfirmationRule; ComputeFormula(); });
        AntifraudPresetCommand = new RelayCommand(() => SelectPreset(Lab4PresetKeys.AntifraudImplication));
        CompareRulesCommand = new RelayCommand(CompareRules);
        ComparisonPresetCommand = new RelayCommand(key => LoadComparisonPreset(key as string));
        LoadComparisonPreset(Lab4PresetKeys.TariffEquivalence);
        ComputeNumber();
    }

    private void ComputeNumber()
    {
        NumberError = "";
        if (!TryGetVariableCount(out int variables))
        {
            NumberError = $"Введите от {BooleanFunctionService.MinVariables} до {DisplayVariableLimit} признаков.";
            NumberResult = null;
            return;
        }
        if (!long.TryParse(FunctionNumberInput, out long number) || number < 0)
        {
            NumberError = "Номер правила должен быть неотрицательным целым числом.";
            NumberResult = null;
            return;
        }
        try
        {
            var (table, forms) = _service.ComputeFromNumber(variables, number);
            NumberResult = new FunctionResultViewModel(table, forms, $"Правило {number}. Сочетаний признаков: {table.RowCount}.");
        }
        catch (ArgumentOutOfRangeException ex) { NumberError = ex.Message; NumberResult = null; }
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
        FormulaError = "";
        ExpandedFormula = "";
        if (string.IsNullOrWhiteSpace(FormulaInput))
        {
            FormulaError = "Введите условие проведения операции.";
            FormulaResult = null;
            return;
        }
        try
        {
            var computed = _service.ComputeFromFormula(FormulaInput, DisplayVariableLimit);
            ExpandedFormula = FormulaInput.Contains("->", StringComparison.Ordinal)
                ? "Развёртывание: A -> B ≡ !A | B"
                : FormulaInput.Contains('^') ? "Развёртывание: A ^ B ≡ (A & !B) | (!A & B)"
                : FormulaInput.Contains('=') ? "Развёртывание: A = B ≡ (!A | B) & (!B | A)"
                : "";
            FormulaResult = new FunctionResultViewModel(computed.Table, computed.DnfKnf,
                $"Сочетаний признаков: {computed.Table.RowCount}. Обратная польская запись: {string.Join(" ", computed.RpnTokens.Select(token => token.Value))}");
        }
        catch (FormatException ex) { FormulaError = ex.Message; FormulaResult = null; }
        catch (ArgumentException ex) { FormulaError = ex.Message; FormulaResult = null; }
    }

    private void CompareRules()
    {
        try
        {
            var result = _service.CheckEquivalence(CurrentRule, ProposedRule, DisplayVariableLimit);
            ComparisonResult = result.AreEquivalent
                ? "Правила дают одинаковые решения на всех сочетаниях признаков. Контр-слова нет."
                : $"Правила расходятся. Первое контр-слово: {result.CounterwordText()}";
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            ComparisonResult = ex.Message;
        }
    }

    private void LoadComparisonPreset(string? key)
    {
        (CurrentRule, ProposedRule, ComparisonContext) = key switch
        {
            Lab4PresetKeys.CounterExample => ("p | q", "p & q",
                "Запуск проверки: p означает сумму больше 5 000 ₽, q означает операцию с лимитом или комиссией. Единица означает, что проверка запускается."),
            "confirmation" => (ConfirmationRule, "!x1 | x2",
                "Подтверждение клиента: x1 означает, что подтверждение требуется, x2 означает, что оно получено."),
            _ => (TariffRule, "p",
                "Оплата услуги: p означает, что средств достаточно, q означает, что применён кэшбэк. Проверьте, можно ли упростить условие допуска.")
        };
        CompareRules();
    }

    public void SelectPreset(string presetKey)
    {
        if (presetKey == Lab4PresetKeys.Number11)
        {
            SelectedTabIndex = 0;
            NumberPresetCommand.Execute(null);
        }
        else if (presetKey == Lab4PresetKeys.AntifraudImplication)
        {
            SelectedTabIndex = 1;
            FormulaInput = AntifraudRule;
            ComputeFormula();
        }
        else if (presetKey is Lab4PresetKeys.TariffEquivalence or Lab4PresetKeys.CounterExample)
        {
            SelectedTabIndex = 2;
            LoadComparisonPreset(presetKey);
        }
    }
}
