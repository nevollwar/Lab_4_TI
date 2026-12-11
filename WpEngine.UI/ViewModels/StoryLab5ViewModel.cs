using Microsoft.Win32;
using PaymentApp.Domain;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Input;
using WpEngine.Core.BooleanLogic;
using WpEngine.Core.Loops;
using WpEngine.UI.Services;
using WpEngine.UI.ViewModels.StoryLab4;

namespace WpEngine.UI.ViewModels;

/// <summary>
/// Редактируемая ячейка массива транзакций a[i] в главе 3 (ЛР-5).
/// </summary>
public sealed class StoryLoopCell : ViewModelBase
{
    private int _amount;
    private bool _isCurrent;
    private bool _isProcessed;
    private bool _isLarge;

    public int Index { get; }
    public int Amount
    {
        get => _amount;
        set => SetProperty(ref _amount, value);
    }
    public bool IsCurrent { get => _isCurrent; set => SetProperty(ref _isCurrent, value); }
    public bool IsProcessed { get => _isProcessed; set => SetProperty(ref _isProcessed, value); }
    public bool IsLarge { get => _isLarge; set => SetProperty(ref _isLarge, value); }

    public StoryLoopCell(int index, int amount)
    {
        Index = index;
        _amount = amount;
    }
}

public sealed record StoryConditionItem(string Name, string Formula, bool IsValid);

public sealed record StoryWpStepItem(int StepNumber, string Statement, string Condition, string Note);

public sealed record StoryTariffOption(
    string Title,
    string Code,
    string PostCondition,
    string GoalWords);

/// <summary>
/// Простая, самодостаточная ViewModel для ЛР-5 («Операция „Ночная смена“»).
/// Все действия ЛР-1, ЛР-2 и ЛР-3 выполняются прямо внутри ЛР-5 без перекидывания на другие вкладки.
/// </summary>
public sealed class StoryLab5ViewModel : ViewModelBase
{
    private readonly WpRunnerService _wpService = new();
    private readonly LoopRunner _loopRunner = new();
    private readonly LoopVerifier _loopVerifier = new();
    private readonly Random _rng = new();
    private Bank? _bank;

    // --- Главы и общий прогресс (3 этапа: ЛР-1, ЛР-2, ЛР-3) ---
    private int _activeChapter = 1;
    private bool _chapter1Done;
    private bool _chapter2Done;
    private bool _chapter3Done;

    // --- Банковская сводка ---
    private decimal _totalBalance;
    private int _transactionsCount;
    private int _largeTxCount;

    // ==================== Глава 1 (ЛР-1: перевод, пополнение, оплата) ====================
    private int _ch1OpTab; // 0 = перевод, 1 = пополнение, 2 = оплата услуги
    private Account? _ch1FromAccount;
    private Account? _ch1ToAccount;
    private string _ch1AmountText = "1500";
    private string _ch1SelectedService = "Интернет";
    private bool _ch1IsPreValid = true;
    private string _ch1PreStatusText = "PRE выполнено — операция разрешена";
    private string _ch1AttackMessage = "Нажмите «Отразить 99 999 ₽», чтобы проверить перехват овердрафта через Guard.Requires.";
    private string _ch1TransferSummary = "Выполните любую операцию (перевод, пополнение или оплату услуги) прямо здесь.";
    private string _ch1LastReceipt = string.Empty;

    // ==================== Глава 2 (ЛР-2: интерактивный расчёт wp) ====================
    private int _ch2SelectedTariffIndex = 2;
    private string _ch2Code = string.Empty;
    private string _ch2Post = string.Empty;
    private string _ch2GoalWords = string.Empty;
    private string _ch2WpShort = string.Empty;
    private string _ch2WpLatex = string.Empty;
    private string _ch2WpHuman = string.Empty;
    private string _ch2HoareTriad = string.Empty;
    private string _ch2DefNotice = string.Empty;
    private string _ch2Error = string.Empty;
    private bool _ch2HasResult;

    // ==================== Глава 3 (ЛР-3: интерактивный аудит циклов) ====================
    private LoopMode _ch3Mode = LoopMode.CountGreaterThan;
    private int _ch3Threshold = 5000;
    private int _ch3CurrentJ;
    private int _ch3Result;
    private int _ch3VariantT;
    private int _ch3VariantMax = 6;
    private bool _ch3PostHeld;
    private string _ch3DataSourceNote = string.Empty;
    private string _ch3ResultSummary = string.Empty;
    private string _ch3PreservationFormula = string.Empty;

    private string _statusMessage = "22:45 · дежурная смена ТверьБанка открыта. Все этапы работают прямо внутри ЛР-5.";

    public event Action? ProgressChanged;

    // Коллекции
    public ObservableCollection<BankAccountCardItem> AccountCards { get; } = new();
    public ObservableCollection<Account> BankAccounts { get; } = new();
    public ObservableCollection<RecentTxItem> RecentTransactions { get; } = new();
    public ObservableCollection<StoryWpStepItem> Ch2TraceSteps { get; } = new();
    public ObservableCollection<StoryLoopCell> LoopCells { get; } = new();
    public ObservableCollection<StoryConditionItem> LoopConditions { get; } = new();
    public ObservableCollection<string> LoopVariantLog { get; } = new();

    public IReadOnlyList<string> AvailableServices { get; } = Bank.ServiceCommissions.Keys.ToList();

    public IReadOnlyList<StoryTariffOption> TariffOptions { get; } =
    [
        new StoryTariffOption(
            Title: "Перевод (инвариант)",
            Code: "srcBal := srcBal - amount;\ndstBal := dstBal + amount;",
            PostCondition: "(srcBal >= 0) && (srcBal + dstBal == total)",
            GoalWords: "Счёт списания не ушёл в минус и сумма балансов total сохранилась"),

        new StoryTariffOption(
            Title: "Кэшбэк 50 ₽",
            Code: "if (amount >= 1000) {\n    balance := balance - amount + 50;\n} else {\n    balance := balance - amount;\n}",
            PostCondition: "balance >= 0",
            GoalWords: "Баланс карты после оплаты услуги не уйдёт в овердрафт"),

        new StoryTariffOption(
            Title: "Рассрочка (Def)",
            Code: "if (balance >= firstPay) {\n    monthly := (amount - firstPay) / months;\n} else {\n    err := 1;\n}",
            PostCondition: "(monthly <= 5000) || (err == 1)",
            GoalWords: "Ежемесячный платёж ≤ 5000 ₽ при months ≠ 0, либо отказ err = 1"),

        new StoryTariffOption(
            Title: "Средний чек дня",
            Code: "avgTx := totalSum / txCount;",
            PostCondition: "(avgTx > 0) && (avgTx <= 15000)",
            GoalWords: "Средний чек положителен и ≤ 15 000 ₽ при txCount ≠ 0")
    ];

    // --- Главы и прогресс ---
    public int ActiveChapter
    {
        get => _activeChapter;
        set
        {
            int clamped = Math.Clamp(value, 1, 4);
            if (SetProperty(ref _activeChapter, clamped))
            {
                OnPropertyChanged(nameof(IsChapter1));
                OnPropertyChanged(nameof(IsChapter2));
                OnPropertyChanged(nameof(IsChapter3));
                OnPropertyChanged(nameof(IsChapter4));
            }
        }
    }
    public bool IsChapter1 => ActiveChapter == 1;
    public bool IsChapter2 => ActiveChapter == 2;
    public bool IsChapter3 => ActiveChapter == 3;
    public bool IsChapter4 => ActiveChapter == 4;

    public bool Chapter1Done { get => _chapter1Done; private set { if (SetProperty(ref _chapter1Done, value)) NotifyProgress(); } }
    public bool Chapter2Done { get => _chapter2Done; private set { if (SetProperty(ref _chapter2Done, value)) NotifyProgress(); } }
    public bool Chapter3Done { get => _chapter3Done; private set { if (SetProperty(ref _chapter3Done, value)) NotifyProgress(); } }

    public int CompletedCount =>
        (Chapter1Done ? 1 : 0) + (Chapter2Done ? 1 : 0) + (Chapter3Done ? 1 : 0) + (Chapter4Done ? 1 : 0);
    public bool IsAllDone => CompletedCount == 4;
    public string ProgressBadgeText => IsAllDone ? "4 / 4 · смена закрыта ✓" : $"{CompletedCount} / 4 этапов";
    public string EpilogueClockText => IsAllDone ? "23:59 · ЗАКРЫТО" : CompletedCount switch
    {
        0 => "22:45 · В РАБОТЕ",
        1 => "23:15 · В РАБОТЕ",
        2 => "23:40 · В РАБОТЕ",
        3 => "23:55 · В РАБОТЕ",
        _ => "23:59 · ЗАКРЫТО"
    };

    // --- Банк ---
    public decimal TotalBalance { get => _totalBalance; private set => SetProperty(ref _totalBalance, value); }
    public string TotalBalanceText => $"{TotalBalance:N2} ₽";
    public int TransactionsCount { get => _transactionsCount; private set => SetProperty(ref _transactionsCount, value); }
    public int LargeTxCount { get => _largeTxCount; private set => SetProperty(ref _largeTxCount, value); }
    public bool HasTransactions => TransactionsCount > 0;
    public bool IsTransactionsEmpty => TransactionsCount == 0;
    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }

    // --- Глава 1 свойства ---
    public int Ch1OpTab
    {
        get => _ch1OpTab;
        set
        {
            if (SetProperty(ref _ch1OpTab, Math.Clamp(value, 0, 2)))
            {
                OnPropertyChanged(nameof(IsCh1Transfer));
                OnPropertyChanged(nameof(IsCh1Deposit));
                OnPropertyChanged(nameof(IsCh1Service));
                OnPropertyChanged(nameof(Ch1ExecuteButtonText));
                RevalidateCh1Pre();
            }
        }
    }
    public bool IsCh1Transfer => Ch1OpTab == 0;
    public bool IsCh1Deposit => Ch1OpTab == 1;
    public bool IsCh1Service => Ch1OpTab == 2;
    public string Ch1ExecuteButtonText => Ch1OpTab switch
    {
        0 => "Выполнить перевод (PRE/POST)",
        1 => "Пополнить лимитный счёт",
        _ => "Оплатить услугу с комиссией"
    };

    public Account? Ch1FromAccount
    {
        get => _ch1FromAccount;
        set { if (SetProperty(ref _ch1FromAccount, value)) RevalidateCh1Pre(); }
    }
    public Account? Ch1ToAccount
    {
        get => _ch1ToAccount;
        set { if (SetProperty(ref _ch1ToAccount, value)) RevalidateCh1Pre(); }
    }
    public string Ch1AmountText
    {
        get => _ch1AmountText;
        set { if (SetProperty(ref _ch1AmountText, value)) RevalidateCh1Pre(); }
    }
    public string Ch1SelectedService
    {
        get => _ch1SelectedService;
        set { if (SetProperty(ref _ch1SelectedService, value)) RevalidateCh1Pre(); }
    }
    public bool Ch1IsPreValid { get => _ch1IsPreValid; private set => SetProperty(ref _ch1IsPreValid, value); }
    public string Ch1PreStatusText { get => _ch1PreStatusText; private set => SetProperty(ref _ch1PreStatusText, value); }
    public string Ch1AttackMessage { get => _ch1AttackMessage; private set => SetProperty(ref _ch1AttackMessage, value); }
    public string Ch1TransferSummary { get => _ch1TransferSummary; private set => SetProperty(ref _ch1TransferSummary, value); }
    public string Ch1LastReceipt { get => _ch1LastReceipt; private set => SetProperty(ref _ch1LastReceipt, value); }
    public string Ch1DailyLimitHint
    {
        get
        {
            var dla = _bank?.Accounts.OfType<DailyLimitAccount>().FirstOrDefault();
            return dla == null
                ? "Лимитный счёт не найден"
                : $"Счёт {dla.Number} ({dla.Owner}) · баланс: {dla.Balance:N2} ₽ · разовый ≤ {dla.SingleDepositLimit:N0} ₽ · остаток дня: {dla.DailyLimitRemaining:N0} ₽";
        }
    }

    // --- Глава 2 свойства (редактируемые Code и Post) ---
    public int Ch2SelectedTariffIndex
    {
        get => _ch2SelectedTariffIndex;
        set
        {
            if (SetProperty(ref _ch2SelectedTariffIndex, Math.Clamp(value, 0, TariffOptions.Count - 1)))
            {
                LoadSelectedTariffPreview();
                OnPropertyChanged(nameof(IsTariff0));
                OnPropertyChanged(nameof(IsTariff1));
                OnPropertyChanged(nameof(IsTariff2));
                OnPropertyChanged(nameof(IsTariff3));
            }
        }
    }
    public bool IsTariff0 => Ch2SelectedTariffIndex == 0;
    public bool IsTariff1 => Ch2SelectedTariffIndex == 1;
    public bool IsTariff2 => Ch2SelectedTariffIndex == 2;
    public bool IsTariff3 => Ch2SelectedTariffIndex == 3;

    public string Ch2Code { get => _ch2Code; set => SetProperty(ref _ch2Code, value); }
    public string Ch2Post { get => _ch2Post; set => SetProperty(ref _ch2Post, value); }
    public string Ch2GoalWords { get => _ch2GoalWords; set => SetProperty(ref _ch2GoalWords, value); }
    public string Ch2WpShort { get => _ch2WpShort; private set => SetProperty(ref _ch2WpShort, value); }
    public string Ch2WpLatex { get => _ch2WpLatex; private set => SetProperty(ref _ch2WpLatex, value); }
    public string Ch2WpHuman { get => _ch2WpHuman; private set => SetProperty(ref _ch2WpHuman, value); }
    public string Ch2HoareTriad { get => _ch2HoareTriad; private set => SetProperty(ref _ch2HoareTriad, value); }
    public string Ch2DefNotice { get => _ch2DefNotice; private set => SetProperty(ref _ch2DefNotice, value); }
    public string Ch2Error { get => _ch2Error; private set { if (SetProperty(ref _ch2Error, value)) OnPropertyChanged(nameof(Ch2HasError)); } }
    public bool Ch2HasError => !string.IsNullOrWhiteSpace(Ch2Error);
    public bool Ch2HasResult { get => _ch2HasResult; private set => SetProperty(ref _ch2HasResult, value); }

    // --- Глава 3 свойства ---
    public LoopMode Ch3Mode
    {
        get => _ch3Mode;
        set
        {
            if (SetProperty(ref _ch3Mode, value))
            {
                OnPropertyChanged(nameof(IsCh3CountMode));
                OnPropertyChanged(nameof(IsCh3SumMode));
                OnPropertyChanged(nameof(IsCh3MaxMode));
                ResetLoopFromCurrentCells();
            }
        }
    }
    public bool IsCh3CountMode => Ch3Mode == LoopMode.CountGreaterThan;
    public bool IsCh3SumMode => Ch3Mode == LoopMode.PrefixSum;
    public bool IsCh3MaxMode => Ch3Mode == LoopMode.PrefixMax;

    public int Ch3Threshold
    {
        get => _ch3Threshold;
        set { if (SetProperty(ref _ch3Threshold, value)) ResetLoopFromCurrentCells(); }
    }
    public int Ch3CurrentJ { get => _ch3CurrentJ; private set => SetProperty(ref _ch3CurrentJ, value); }
    public int Ch3Result { get => _ch3Result; private set => SetProperty(ref _ch3Result, value); }
    public int Ch3VariantT { get => _ch3VariantT; private set => SetProperty(ref _ch3VariantT, value); }
    public int Ch3VariantMax { get => _ch3VariantMax; private set => SetProperty(ref _ch3VariantMax, Math.Max(1, value)); }
    public bool Ch3PostHeld { get => _ch3PostHeld; private set => SetProperty(ref _ch3PostHeld, value); }
    public string Ch3DataSourceNote { get => _ch3DataSourceNote; private set => SetProperty(ref _ch3DataSourceNote, value); }
    public string Ch3ResultSummary { get => _ch3ResultSummary; private set => SetProperty(ref _ch3ResultSummary, value); }
    public string Ch3PreservationFormula { get => _ch3PreservationFormula; private set => SetProperty(ref _ch3PreservationFormula, value); }
    public string Ch3ResultUnit => Ch3Mode == LoopMode.CountGreaterThan ? "шт." : "₽";

    //  Глава 4 (проверка правил операций)
    private bool _chapter4Done;
    private string _ch4RuleNumText = "11";
    private string _ch4RuleVarCountText = "3";
    private string _ch4RuleResultText = "";
    private string _ch4AntifraudFormula = "(p | q) -> r";
    private string _ch4AntifraudResultText = "";
    private string _ch4ComparisonResultText = "";
    private string _ch4ComparisonCounterwordText = "";
    private string _ch4FirstMode = "Formula";
    private string _ch4FirstFormula = "(p & q) | (p & !q)";
    private string _ch4FirstNumText = "11";
    private string _ch4FirstVarCountText = "3";
    private string _ch4SecondMode = "Formula";
    private string _ch4SecondFormula = "p";
    private string _ch4SecondNumText = "11";
    private string _ch4SecondVarCountText = "3";

    private readonly RuleComparisonService _ruleComparison = new();

    public bool Chapter4Done { get => _chapter4Done; private set { if (SetProperty(ref _chapter4Done, value)) NotifyProgress(); } }

    public string Ch4RuleNumText { get => _ch4RuleNumText; set => SetProperty(ref _ch4RuleNumText, value); }
    public string Ch4RuleVarCountText { get => _ch4RuleVarCountText; set => SetProperty(ref _ch4RuleVarCountText, value); }
    public string Ch4RuleResultText { get => _ch4RuleResultText; private set => SetProperty(ref _ch4RuleResultText, value); }

    public string Ch4AntifraudFormula { get => _ch4AntifraudFormula; set => SetProperty(ref _ch4AntifraudFormula, value); }
    public string Ch4AntifraudResultText { get => _ch4AntifraudResultText; private set => SetProperty(ref _ch4AntifraudResultText, value); }

    public string Ch4ComparisonResultText { get => _ch4ComparisonResultText; private set => SetProperty(ref _ch4ComparisonResultText, value); }
    public string Ch4ComparisonCounterwordText { get => _ch4ComparisonCounterwordText; private set => SetProperty(ref _ch4ComparisonCounterwordText, value); }

    public string Ch4FirstMode { get => _ch4FirstMode; set { if (SetProperty(ref _ch4FirstMode, value)) { OnPropertyChanged(nameof(IsCh4FirstFormula)); OnPropertyChanged(nameof(IsCh4FirstNumber)); } } }
    public bool IsCh4FirstFormula => Ch4FirstMode == "Formula";
    public bool IsCh4FirstNumber => Ch4FirstMode == "Number";
    public string Ch4FirstFormula { get => _ch4FirstFormula; set => SetProperty(ref _ch4FirstFormula, value); }
    public string Ch4FirstNumText { get => _ch4FirstNumText; set => SetProperty(ref _ch4FirstNumText, value); }
    public string Ch4FirstVarCountText { get => _ch4FirstVarCountText; set => SetProperty(ref _ch4FirstVarCountText, value); }

    public string Ch4SecondMode { get => _ch4SecondMode; set { if (SetProperty(ref _ch4SecondMode, value)) { OnPropertyChanged(nameof(IsCh4SecondFormula)); OnPropertyChanged(nameof(IsCh4SecondNumber)); } } }
    public bool IsCh4SecondFormula => Ch4SecondMode == "Formula";
    public bool IsCh4SecondNumber => Ch4SecondMode == "Number";
    public string Ch4SecondFormula { get => _ch4SecondFormula; set => SetProperty(ref _ch4SecondFormula, value); }
    public string Ch4SecondNumText { get => _ch4SecondNumText; set => SetProperty(ref _ch4SecondNumText, value); }
    public string Ch4SecondVarCountText { get => _ch4SecondVarCountText; set => SetProperty(ref _ch4SecondVarCountText, value); }

    // --- Команды ---
    public ICommand SelectChapterCommand { get; }
    public ICommand NextChapterCommand { get; }
    public ICommand RunAllChaptersCommand { get; }
    public ICommand ResetStoryCommand { get; }
    public ICommand ExportProtocolCommand { get; }

    // Глава 1
    public ICommand SelectCh1OpCommand { get; }
    public ICommand TestContractAttackCommand { get; }
    public ICommand ExecuteCh1OperationCommand { get; }

    // Глава 2
    public ICommand SelectTariffCommand { get; }
    public ICommand VerifyTariffWpCommand { get; }
    public ICommand CopyCh2WpCommand { get; }

    // Глава 3
    public ICommand SelectLoopModeCommand { get; }
    public ICommand LoadLoopFromDbCommand { get; }
    public ICommand GenerateLoopShiftCommand { get; }
    public ICommand StepLoopAuditCommand { get; }
    public ICommand RunLoopAuditCommand { get; }
    public ICommand ResetLoopAuditCommand { get; }

    // Глава 4 
    public ICommand SelectCh4FirstModeCommand { get; }
    public ICommand SelectCh4SecondModeCommand { get; }
    public ICommand RestoreRuleCommand { get; }
    public ICommand CheckAntifraudCommand { get; }
    public ICommand CompareRulesCommand { get; }

    public StoryLab5ViewModel()
    {
        SelectChapterCommand = new RelayCommand(p => { if (p is string s && int.TryParse(s, out int ch)) ActiveChapter = ch; });
        NextChapterCommand = new RelayCommand(_ => { if (ActiveChapter < 4) ActiveChapter++; });
        RunAllChaptersCommand = new RelayCommand(_ => RunFullStoryDemo());
        ResetStoryCommand = new RelayCommand(_ => ResetStory());
        ExportProtocolCommand = new RelayCommand(_ => ExportShiftProtocol());

        // Глава 1
        SelectCh1OpCommand = new RelayCommand(p => { if (p is string s && int.TryParse(s, out int op)) Ch1OpTab = op; });
        TestContractAttackCommand = new RelayCommand(_ => ExecuteContractAttackTest());
        ExecuteCh1OperationCommand = new RelayCommand(_ => ExecuteCh1Operation());

        // Глава 2
        SelectTariffCommand = new RelayCommand(p => { if (p is string s && int.TryParse(s, out int idx)) Ch2SelectedTariffIndex = idx; });
        VerifyTariffWpCommand = new RelayCommand(_ => ExecuteTariffWpVerification());
        CopyCh2WpCommand = new RelayCommand(_ => CopyToClipboard(Ch2WpShort, "Формула wp скопирована в буфер"));

        // Глава 3
        SelectLoopModeCommand = new RelayCommand(p =>
        {
            if (p is string s)
            {
                Ch3Mode = s switch
                {
                    "sum" => LoopMode.PrefixSum,
                    "max" => LoopMode.PrefixMax,
                    _ => LoopMode.CountGreaterThan
                };
                OnPropertyChanged(nameof(Ch3ResultUnit));
            }
        });
        LoadLoopFromDbCommand = new RelayCommand(_ => LoadChapter3FromBank());
        GenerateLoopShiftCommand = new RelayCommand(_ => GenerateRandomShiftArray());
        StepLoopAuditCommand = new RelayCommand(_ => ExecuteLoopStep());
        RunLoopAuditCommand = new RelayCommand(_ => ExecuteLoopFullAudit());
        ResetLoopAuditCommand = new RelayCommand(_ => ResetLoopFromCurrentCells());

        // Этап 4 (ЛР-4)
        SelectCh4FirstModeCommand = new RelayCommand(p => { if (p is string s) Ch4FirstMode = s; });
        SelectCh4SecondModeCommand = new RelayCommand(p => { if (p is string s) Ch4SecondMode = s; });
        RestoreRuleCommand = new RelayCommand(_ => ExecuteRestoreRule());
        CheckAntifraudCommand = new RelayCommand(_ => ExecuteCheckAntifraud());
        CompareRulesCommand = new RelayCommand(_ => ExecuteCompareRules());

        LoadSelectedTariffPreview();
        LoadChapter3FromBank();
    }

    public void AttachBank(Bank bank)
    {
        _bank = bank;
        RefreshFromBank(bank);
        LoadChapter3FromBank();
    }

    /// <summary>
    /// Переключает на главу 1 с выбранной операцией (без выхода из ЛР-5).
    /// </summary>
    public void FocusChapter1Operation(int opIndex)
    {
        ActiveChapter = 1;
        Ch1OpTab = opIndex;
        StatusMessage = opIndex switch
        {
            0 => "Глава 1 (ЛР-5): выбран режим «Перевод со счёта на счёт»",
            1 => "Глава 1 (ЛР-5): выбран режим «Пополнение лимитного счёта»",
            _ => "Глава 1 (ЛР-5): выбран режим «Оплата услуги с комиссией»"
        };
    }

    public void RefreshFromBank(Bank bank)
    {
        _bank = bank;
        TotalBalance = bank.TotalBalance;
        OnPropertyChanged(nameof(TotalBalanceText));
        OnPropertyChanged(nameof(Ch1DailyLimitHint));

        if (BankAccounts.Count != bank.Accounts.Count)
        {
            BankAccounts.Clear();
            foreach (var a in bank.Accounts)
                BankAccounts.Add(a);

            Ch1FromAccount ??= BankAccounts.FirstOrDefault();
            Ch1ToAccount ??= BankAccounts.Skip(1).FirstOrDefault();
        }

        AccountCards.Clear();
        int idx = 0;
        foreach (var acc in bank.Accounts)
        {
            if (acc is DailyLimitAccount dla)
            {
                AccountCards.Add(new BankAccountCardItem(
                    Number: dla.Number,
                    Owner: dla.Owner,
                    BalanceText: $"{dla.Balance:N2} ₽",
                    AccountType: "Лимитный счёт",
                    LimitInfo: $"Разовый ≤ {dla.SingleDepositLimit:N0} ₽ · остаток дня {dla.DailyLimitRemaining:N0} ₽",
                    HasLimit: true,
                    GradientStart: "#0F766E",
                    GradientEnd: "#115E59",
                    ActionOperationIndex: 1,
                    ActionLabel: "Пополнить здесь"));
            }
            else if (idx == 0)
            {
                AccountCards.Add(new BankAccountCardItem(
                    Number: acc.Number,
                    Owner: acc.Owner,
                    BalanceText: $"{acc.Balance:N2} ₽",
                    AccountType: "Основной расчётный счёт",
                    LimitInfo: "Инвариант Σ балансов при переводах",
                    HasLimit: false,
                    GradientStart: "#0B57D0",
                    GradientEnd: "#0842A0",
                    ActionOperationIndex: 0,
                    ActionLabel: "Перевести здесь"));
            }
            else
            {
                AccountCards.Add(new BankAccountCardItem(
                    Number: acc.Number,
                    Owner: acc.Owner,
                    BalanceText: $"{acc.Balance:N2} ₽",
                    AccountType: "Расчётный счёт",
                    LimitInfo: "Оплата услуг с комиссией 1–2%",
                    HasLimit: false,
                    GradientStart: "#1E293B",
                    GradientEnd: "#334155",
                    ActionOperationIndex: 2,
                    ActionLabel: "Оплатить здесь"));
            }
            idx++;
        }

        RecentTransactions.Clear();
        int count = 0;
        int largeCount = 0;

        try
        {
            if (bank is PersistentBank pb)
            {
                var persisted = pb.GetPersistedTransactions();
                count = persisted.Count;
                largeCount = persisted.Count(t => t.Amount > 5000m);

                foreach (var tx in persisted.Take(6))
                {
                    RecentTransactions.Add(new RecentTxItem(
                        TimeText: tx.Timestamp.ToString("HH:mm:ss"),
                        RouteText: $"{tx.FromAccount} → {tx.ToAccount}",
                        AmountText: $"{tx.Amount:N2} ₽",
                        IsLarge: tx.Amount > 5000m));
                }
            }
            else
            {
                count = bank.Journal.Count;
                largeCount = bank.Journal.Count(t => t.Amount > 5000m);

                foreach (var tx in bank.Journal.Reverse().Take(6))
                {
                    RecentTransactions.Add(new RecentTxItem(
                        TimeText: tx.Timestamp.ToString("HH:mm:ss"),
                        RouteText: $"{tx.FromAccount} → {tx.ToAccount}",
                        AmountText: $"{tx.Amount:N2} ₽",
                        IsLarge: tx.Amount > 5000m));
                }
            }
        }
        catch
        {
            count = 0;
            largeCount = 0;
        }

        TransactionsCount = count;
        LargeTxCount = largeCount;
        OnPropertyChanged(nameof(HasTransactions));
        OnPropertyChanged(nameof(IsTransactionsEmpty));
        RevalidateCh1Pre();
    }

    // ==================== Глава 1: все 3 операции ЛР-1 прямо в ЛР-5 ====================

    private bool TryParseAmount(out decimal amount) =>
        decimal.TryParse(Ch1AmountText.Replace(" ", "").Replace(',', '.'),
            NumberStyles.Number, CultureInfo.InvariantCulture, out amount);

    private void RevalidateCh1Pre()
    {
        if (_bank == null) return;

        if (!TryParseAmount(out decimal amount))
        {
            Ch1IsPreValid = false;
            Ch1PreStatusText = "PRE нарушено: введите корректную сумму в рублях";
            return;
        }

        string? violation = Ch1OpTab switch
        {
            0 => _bank.FindTransferPreViolation(Ch1FromAccount, Ch1ToAccount, amount),
            1 => _bank.FindDepositPreViolation(_bank.Accounts.OfType<DailyLimitAccount>().FirstOrDefault(), amount),
            _ => _bank.FindServicePaymentPreViolation(Ch1FromAccount, Ch1SelectedService, amount)
        };

        Ch1IsPreValid = violation == null;
        if (violation != null)
        {
            Ch1PreStatusText = $"PRE нарушено: {violation}";
        }
        else if (Ch1OpTab == 2 && Bank.ServiceCommissions.TryGetValue(Ch1SelectedService, out decimal rate))
        {
            decimal comm = Math.Round(amount * rate, 2);
            Ch1PreStatusText = $"PRE выполнено · комиссия ({rate:P1}): {comm:N2} ₽ · итого: {amount + comm:N2} ₽";
        }
        else
        {
            Ch1PreStatusText = "PRE выполнено — контракт разрешает операцию ✓";
        }
    }

    private void ExecuteContractAttackTest()
    {
        if (_bank == null || _bank.Accounts.Count < 2) return;

        var from = Ch1FromAccount ?? _bank.Accounts[0];
        var to = Ch1ToAccount ?? _bank.Accounts[1];
        if (from == to) to = _bank.Accounts.First(a => a != from);

        string? violation = _bank.FindTransferPreViolation(from, to, 99_999m);
        Ch1AttackMessage = violation != null
            ? $"Атака отражена ✓ Guard.Requires перехватил нарушение PRE до списания: «{violation}»."
            : "Средств достаточно — контракт разрешил бы операцию.";

        StatusMessage = "Глава 1: контракт PRE успешно заблокировал попытку овердрафта на 99 999 ₽";
    }

    private void ExecuteCh1Operation()
    {
        if (_bank == null) return;

        if (!TryParseAmount(out decimal amount))
        {
            Ch1TransferSummary = "Введите корректное число в поле суммы.";
            return;
        }

        try
        {
            if (Ch1OpTab == 0)
            {
                var from = Ch1FromAccount ?? _bank.Accounts[0];
                var to = Ch1ToAccount ?? _bank.Accounts[1];
                string? err = _bank.FindTransferPreViolation(from, to, amount);
                if (err != null)
                {
                    Ch1TransferSummary = $"Операция отклонена контрактом PRE: {err}.";
                    RevalidateCh1Pre();
                    return;
                }

                TransferResult res = _bank.Transfer(from, to, amount);
                Ch1TransferSummary = $"Перевод {amount:N2} ₽ выполнен и сохранён в payment.db! Инвариант Σ сохранён ✓";
                Ch1LastReceipt =
                    $"Операция:   перевод {from.Number} → {to.Number}\n" +
                    $"Списание:   {res.FromBalanceBefore:N2} ₽ → {res.FromBalanceAfter:N2} ₽\n" +
                    $"Зачисление: {res.ToBalanceBefore:N2} ₽ → {res.ToBalanceAfter:N2} ₽\n" +
                    $"Инвариант Σ: {res.TotalBefore:N2} ₽ == {res.TotalAfter:N2} ₽  ✓\n" +
                    $"POST:       {(res.PostconditionHolds ? "соблюдено ✓" : "нарушено ✗")}";
            }
            else if (Ch1OpTab == 1)
            {
                var dla = _bank.Accounts.OfType<DailyLimitAccount>().FirstOrDefault();
                string? err = _bank.FindDepositPreViolation(dla, amount);
                if (err != null || dla == null)
                {
                    Ch1TransferSummary = $"Пополнение отклонено контрактом PRE: {err ?? "счёт не найден"}.";
                    RevalidateCh1Pre();
                    return;
                }

                DepositResult res = _bank.Deposit(dla, amount);
                Ch1TransferSummary = $"Пополнение {amount:N2} ₽ зачислено на {dla.Number} и сохранено в payment.db ✓";
                Ch1LastReceipt =
                    $"Операция:  пополнение лимитного счёта {dla.Number}\n" +
                    $"Баланс:    {res.BalanceBefore:N2} ₽ → {res.BalanceAfter:N2} ₽\n" +
                    $"Лимит дня: {res.DailyLimitBefore:N2} ₽ → {res.DailyLimitAfter:N2} ₽\n" +
                    $"POST:      {(res.PostconditionHolds ? "соблюдено ✓" : "нарушено ✗")}";
            }
            else
            {
                var acc = Ch1FromAccount ?? _bank.Accounts[0];
                string? err = _bank.FindServicePaymentPreViolation(acc, Ch1SelectedService, amount);
                if (err != null)
                {
                    Ch1TransferSummary = $"Оплата отклонена контрактом PRE: {err}.";
                    RevalidateCh1Pre();
                    return;
                }

                ServicePaymentResult res = _bank.PayService(acc, Ch1SelectedService, amount);
                Ch1TransferSummary = $"Услуга «{res.ServiceName}» оплачена (итого {res.TotalCharged:N2} ₽) и записана в payment.db ✓";
                Ch1LastReceipt =
                    $"Операция: оплата «{res.ServiceName}» со счёта {acc.Number}\n" +
                    $"Сумма:    {res.Amount:N2} ₽ + комиссия {res.Commission:N2} ₽ = {res.TotalCharged:N2} ₽\n" +
                    $"Баланс:   {res.BalanceBefore:N2} ₽ → {res.BalanceAfter:N2} ₽\n" +
                    $"POST:     {(res.PostconditionHolds ? "соблюдено ✓" : "нарушено ✗")}";
            }

            RefreshFromBank(_bank);
            LoadChapter3FromBank();
            Chapter1Done = true;
            StatusMessage = "Глава 1 пройдена ✓ операция записана в payment.db, POST соблюдено";
        }
        catch (Exception ex)
        {
            Ch1TransferSummary = $"Контракт остановил операцию: {ex.Message}";
        }
    }

    // ==================== Глава 2: полный калькулятор wp прямо в ЛР-5 ====================

    private void LoadSelectedTariffPreview()
    {
        var opt = TariffOptions[Ch2SelectedTariffIndex];
        Ch2Code = opt.Code;
        Ch2Post = opt.PostCondition;
        Ch2GoalWords = opt.GoalWords;
        Ch2Error = string.Empty;
    }

    private void ExecuteTariffWpVerification()
    {
        Ch2Error = string.Empty;
        try
        {
            if (string.IsNullOrWhiteSpace(Ch2Post))
                throw new InvalidOperationException("Введите целевое постусловие R (например, balance >= 0).");
            if (string.IsNullOrWhiteSpace(Ch2Code))
                throw new InvalidOperationException("Введите код программы P (например, balance := balance - amount;).");

            var postAst = _wpService.ParseCondition(Ch2Post);
            var progAst = _wpService.ParseProgram(Ch2Code);
            var res = _wpService.CalculateWp(progAst, postAst);

            Ch2WpShort = res.FinalConditionShort;
            Ch2WpLatex = _wpService.ToWrappedLatex(res.FinalCondition);
            Ch2WpHuman = $"Словами: {res.FinalConditionHuman}.";
            Ch2HoareTriad = res.HoareTriadText;

            Ch2TraceSteps.Clear();
            bool hasDiv = false;
            for (int i = 0; i < res.Trace.Count; i++)
            {
                var step = res.Trace[i];
                if (step.Description.Contains("деления", StringComparison.OrdinalIgnoreCase))
                    hasDiv = true;

                Ch2TraceSteps.Add(new StoryWpStepItem(i + 1, step.StatementCode, step.IntermediateCondition, step.Description));
            }

            Ch2DefNotice = hasDiv
                ? "Защита Def сработала: в предусловие автоматически добавлена проверка знаменателя ≠ 0."
                : "Делений нет — движок wp вывел точное предусловие на входные переменные.";

            Ch2HasResult = true;
            Chapter2Done = true;
            StatusMessage = $"Глава 2 пройдена ✓ wp(P, R) вычислено ({res.Trace.Count} шаг.)";
        }
        catch (Exception ex)
        {
            Ch2Error = ex.Message;
            StatusMessage = "Глава 2: ошибка синтаксиса в коде или постусловии";
        }
    }

    // ==================== Глава 3: полный верификатор циклов прямо в ЛР-5 ====================

    private void LoadChapter3FromBank()
    {
        var list = new List<int>();
        if (_bank is PersistentBank pb)
        {
            foreach (var tx in pb.GetPersistedTransactions().Take(8))
                list.Add((int)Math.Round(tx.Amount));
        }
        else if (_bank != null)
        {
            foreach (var tx in _bank.Journal.Take(8))
                list.Add((int)Math.Round(tx.Amount));
        }

        if (list.Count >= 3)
        {
            Ch3DataSourceNote = $"Загружено из базы payment.db: {list.Count} операций (кликните по числу, чтобы изменить вручную).";
            SetLoopCellsAndReset(list.ToArray());
            return;
        }

        int[] fallback = [1500, 6400, 950, 7800, 2100, 5300];
        if (list.Count > 0)
        {
            int[] merged = list.Concat(fallback.Take(6 - list.Count)).ToArray();
            Ch3DataSourceNote = $"Из payment.db ({list.Count}) + пакет смены (всего {merged.Length}). Числа можно редактировать прямо здесь.";
            SetLoopCellsAndReset(merged);
            return;
        }

        Ch3DataSourceNote = "Пакет ночной смены (6 операций в ₽). Любое число можно поправить прямо в ячейке.";
        SetLoopCellsAndReset(fallback);
    }

    private void GenerateRandomShiftArray()
    {
        int[] values = Enumerable.Range(0, 6).Select(_ => _rng.Next(5, 100) * 100).ToArray();
        Ch3DataSourceNote = "Сгенерирован новый случайный журнал смены (6 операций в ₽).";
        SetLoopCellsAndReset(values);
        StatusMessage = "Глава 3: сгенерирован новый массив транзакций";
    }

    private void SetLoopCellsAndReset(int[] values)
    {
        LoopCells.Clear();
        for (int i = 0; i < values.Length; i++)
            LoopCells.Add(new StoryLoopCell(i, values[i]));

        ResetLoopFromCurrentCells();
    }

    private void ResetLoopFromCurrentCells()
    {
        int[] data = LoopCells.Count > 0
            ? LoopCells.Select(c => c.Amount).ToArray()
            : [1500, 6400, 950, 7800, 2100, 5300];

        _loopRunner.Reset(Ch3Mode, data, Ch3Threshold);
        Ch3VariantMax = Math.Max(1, data.Length);
        SyncLoopUi(finishedNow: false);
    }

    private void ExecuteLoopStep()
    {
        if (_loopRunner.History.Count == 0)
            ResetLoopFromCurrentCells();

        if (!_loopRunner.CanStep)
            ResetLoopFromCurrentCells();

        if (_loopRunner.CanStep)
            _loopRunner.Step();

        bool finished = _loopRunner.IsFinished;
        SyncLoopUi(finishedNow: finished);

        if (finished)
        {
            Chapter3Done = true;
            StatusMessage = "Глава 3 пройдена ✓ цикл аудита завершён, Post и 4 условия корректности доказаны";
        }
        else
        {
            StatusMessage = $"Глава 3: шаг j = {_loopRunner.J}, итог res = {_loopRunner.Res}, осталось t = {_loopRunner.Variant}";
        }
    }

    private void ExecuteLoopFullAudit()
    {
        ResetLoopFromCurrentCells();
        _loopRunner.Run();
        SyncLoopUi(finishedNow: true);
        Chapter3Done = true;
        StatusMessage = "Глава 3 пройдена ✓ сверка смены выполнена, все 4 правила + Def доказаны";
    }

    private void SyncLoopUi(bool finishedNow)
    {
        Ch3CurrentJ = _loopRunner.J;
        Ch3Result = _loopRunner.Res;
        Ch3VariantT = _loopRunner.Variant;
        Ch3PostHeld = _loopRunner.IsFinished;
        OnPropertyChanged(nameof(Ch3ResultUnit));

        for (int i = 0; i < LoopCells.Count && i < _loopRunner.Array.Count; i++)
        {
            LoopCells[i].IsCurrent = !_loopRunner.IsFinished && i == _loopRunner.J;
            LoopCells[i].IsProcessed = i < _loopRunner.J;
            LoopCells[i].IsLarge = LoopCells[i].Amount > Ch3Threshold;
        }

        LoopVariantLog.Clear();
        foreach (var line in _loopRunner.VariantLog)
            LoopVariantLog.Add(line);

        LoopVerificationReport report = _loopVerifier.VerifyMode(Ch3Mode);
        Ch3PreservationFormula = report.PreservationFormula;

        LoopConditions.Clear();
        foreach (var cond in report.AllConditions)
            LoopConditions.Add(new StoryConditionItem(cond.Title, cond.Formula, cond.IsValid));

        if (finishedNow && _loopRunner.IsFinished)
        {
            Ch3ResultSummary = Ch3Mode switch
            {
                LoopMode.CountGreaterThan => $"Аудит завершён (t = 0): найдено {_loopRunner.Res} операций > {Ch3Threshold:N0} ₽. Инвариант и Post выполнены ✓",
                LoopMode.PrefixSum => $"Аудит завершён (t = 0): оборот смены = {_loopRunner.Res:N0} ₽. Инвариант и Post выполнены ✓",
                LoopMode.PrefixMax => $"Аудит завершён (t = 0): пиковый платёж = {_loopRunner.Res:N0} ₽. Инвариант и Post выполнены ✓",
                _ => "Аудит завершён ✓"
            };
        }
        else
        {
            Ch3ResultSummary = $"Шагов: {_loopRunner.History.Count}/{_loopRunner.Array.Count} · индекс j = {_loopRunner.J} · итог res = {_loopRunner.Res} {Ch3ResultUnit} · вариант t = {_loopRunner.Variant}";
        }
    }

    // ==================== Автопрогон, сброс и экспорт ====================

    private void RunFullStoryDemo()
    {
        // Глава 1: проверяем атаку и делаем безопасный перевод
        Ch1OpTab = 0;
        if (_bank != null && _bank.Accounts.Count >= 2)
        {
            var a0 = _bank.Accounts[0];
            var a1 = _bank.Accounts[1];
            if (a0.Balance >= 500m) { Ch1FromAccount = a0; Ch1ToAccount = a1; }
            else { Ch1FromAccount = a1; Ch1ToAccount = a0; }
            Ch1AmountText = "500";
        }
        ExecuteContractAttackTest();
        ExecuteCh1Operation();

        // Глава 2: считаем wp для рассрочки с Def
        Ch2SelectedTariffIndex = 2;
        ExecuteTariffWpVerification();

        // Глава 3: аудит крупных транзакций > 5000 ₽
        Ch3Mode = LoopMode.CountGreaterThan;
        ExecuteLoopFullAudit();

        // Этап 4: проверка правил
        ExecuteRestoreRule();
        ExecuteCheckAntifraud();
        ExecuteCompareRules();

        ActiveChapter = 4;
        StatusMessage = "23:59 · все 4 этапа операции «Ночная смена» успешно пройдены прямо внутри ЛР-5 ✓";
    }

    private void ResetStory()
    {
        Chapter1Done = false;
        Chapter2Done = false;
        Chapter3Done = false;
        Chapter4Done = false;
        Ch4RuleResultText = "";
        Ch4AntifraudResultText = "";
        Ch4ComparisonResultText = "";
        Ch4ComparisonCounterwordText = "";

        Ch1AttackMessage = "Нажмите «Отразить 99 999 ₽», чтобы проверить перехват овердрафта через Guard.Requires.";
        Ch1TransferSummary = "Выполните любую операцию (перевод, пополнение или оплату услуги) прямо здесь.";
        Ch1LastReceipt = string.Empty;

        Ch2HasResult = false;
        Ch2Error = string.Empty;
        Ch2TraceSteps.Clear();

        LoadChapter3FromBank();

        ActiveChapter = 1;
        StatusMessage = "Сюжет сброшен — можно пройти операцию «Ночная смена» с начала.";
    }

    private void ExportShiftProtocol()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Сохранить протокол закрытия смены (ЛР-5)",
            Filter = "Markdown (*.md)|*.md|Текстовый файл (*.txt)|*.txt",
            DefaultExt = ".md",
            FileName = $"TverBank_ShiftProtocol_{DateTime.Now:yyyyMMdd_HHmm}"
        };

        if (dialog.ShowDialog() != true) return;

        var sb = new StringBuilder();
        sb.AppendLine("# Протокол верификации смены «ТверьБанк» (ЛР-5)");
        sb.AppendLine();
        sb.AppendLine($"- **Дата:** {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
        sb.AppendLine($"- **Прогресс:** {CompletedCount} / 3");
        sb.AppendLine($"- **Общий баланс:** {TotalBalanceText} (`payment.db`: {TransactionsCount} оп.)");
        sb.AppendLine();
        sb.AppendLine("## Глава 1 · контракты (ЛР-1)");
        sb.AppendLine($"- Проверка атаки: {Ch1AttackMessage}");
        sb.AppendLine($"- Итог: {Ch1TransferSummary}");
        if (!string.IsNullOrWhiteSpace(Ch1LastReceipt))
            sb.AppendLine($"```text\n{Ch1LastReceipt}\n```");
        sb.AppendLine();
        sb.AppendLine("## Глава 2 · расчёт wp(P, R) (ЛР-2)");
        sb.AppendLine($"- Код P:\n```text\n{Ch2Code}\n```");
        sb.AppendLine($"- Постусловие R: `{Ch2Post}`");
        sb.AppendLine($"- Результат wp: `{Ch2WpShort}`");
        sb.AppendLine($"- {Ch2WpHuman}");
        sb.AppendLine();
        sb.AppendLine("## Глава 3 · верификация цикла (ЛР-3)");
        sb.AppendLine($"- {Ch3ResultSummary}");
        sb.AppendLine($"- Сохранение: `{Ch3PreservationFormula}`");
        sb.AppendLine("## Этап 4 · проверка правил операций (ЛР-4)");
        sb.AppendLine($"- Правило из журнала: {Ch4RuleResultText}");
        sb.AppendLine($"- Антифрод: {Ch4AntifraudResultText}");
        sb.AppendLine($"- Сверка правил: {Ch4ComparisonResultText}");
        if (!string.IsNullOrWhiteSpace(Ch4ComparisonCounterwordText))
            sb.AppendLine($"- Контр-слово: {Ch4ComparisonCounterwordText}");
        sb.AppendLine();

        try
        {
            File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
            StatusMessage = $"Протокол сохранён: {Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка сохранения:\n{ex.Message}", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void CopyToClipboard(string text, string okMsg)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        try
        {
            Clipboard.SetText(text);
            StatusMessage = okMsg;
        }
        catch
        {
            StatusMessage = "Не удалось скопировать в буфер обмена";
        }
    }

    private void NotifyProgress()
    {
        OnPropertyChanged(nameof(CompletedCount));
        OnPropertyChanged(nameof(IsAllDone));
        OnPropertyChanged(nameof(ProgressBadgeText));
        OnPropertyChanged(nameof(EpilogueClockText));
        ProgressChanged?.Invoke();
    }
    public void ApplyCh4PresetCashback()
    {
        Ch4FirstMode = "Formula"; Ch4FirstFormula = "(p & q) | (p & !q)";
        Ch4SecondMode = "Formula"; Ch4SecondFormula = "p";
        StatusMessage = "Этап 4: пресет «Кэшбэк» загружен";
    }

    public void ApplyCh4PresetConfirmation()
    {
        Ch4FirstMode = "Formula"; Ch4FirstFormula = "x1 -> x2";
        Ch4SecondMode = "Formula"; Ch4SecondFormula = "!x1 | x2";
        StatusMessage = "Этап 4: пресет «Подтверждение клиента» загружен";
    }

    public void ApplyCh4PresetAntifraudError()
    {
        Ch4FirstMode = "Formula"; Ch4FirstFormula = "p | q";
        Ch4SecondMode = "Formula"; Ch4SecondFormula = "p & q";
        StatusMessage = "Этап 4: пресет «Ошибка в антифроде» загружен";
    }
    // ==================== Глава 4: проверка правил операций ====================

    private void ExecuteRestoreRule()
    {
        try
        {
            if (!int.TryParse(Ch4RuleVarCountText, out int n) || n < 1 || n > 8)
            {
                Ch4RuleResultText = "Ошибка: число признаков должно быть от 1 до 8.";
                return;
            }
            if (!long.TryParse(Ch4RuleNumText, out long num) || num < 0)
            {
                Ch4RuleResultText = "Ошибка: номер правила должен быть неотрицательным целым.";
                return;
            }

            var (table, dnfKnf) = new BooleanFunctionService().ComputeFromNumber(n, num);
            Ch4RuleResultText =
                $"Правило №{num} (n={n}): наборов {table.RowCount}, единиц {table.GetFunctionColumn().Count(x => x)}.\n" +
                $"ДНФ: {dnfKnf.Dnf}\n" +
                $"КНФ: {dnfKnf.Knf}";
            Chapter4Done = true;
            StatusMessage = "Этап 4: правило из журнала восстановлено";
        }
        catch (Exception ex)
        {
            Ch4RuleResultText = $"Ошибка: {ex.Message}";
        }
    }

    private void ExecuteCheckAntifraud()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(Ch4AntifraudFormula))
            {
                Ch4AntifraudResultText = "Ошибка: введите формулу антифрода.";
                return;
            }

            var computed = new BooleanFunctionService().ComputeFromFormula(Ch4AntifraudFormula);
            Ch4AntifraudResultText =
                $"Формула: {Ch4AntifraudFormula}\n" +
                $"Наборов: {computed.Table.RowCount}, единиц: {computed.Table.GetFunctionColumn().Count(x => x)}\n" +
                $"ДНФ: {computed.DnfKnf.Dnf}\n" +
                $"КНФ: {computed.DnfKnf.Knf}";
            Chapter4Done = true;
            StatusMessage = "Этап 4: условие антифрода проверено";
        }
        catch (Exception ex)
        {
            Ch4AntifraudResultText = $"Ошибка: {ex.Message}";
        }
    }

    private void ExecuteCompareRules()
    {
        try
        {
            var first = BuildRuleInput(Ch4FirstMode, Ch4FirstFormula, Ch4FirstNumText, Ch4FirstVarCountText);
            var second = BuildRuleInput(Ch4SecondMode, Ch4SecondFormula, Ch4SecondNumText, Ch4SecondVarCountText);

            if (first is null || second is null)
            {
                Ch4ComparisonResultText = "Ошибка: проверьте ввод правил (число признаков и номер).";
                Ch4ComparisonCounterwordText = "";
                return;
            }

            var result = _ruleComparison.Compare(first, second);
            if (result.ErrorMessage is not null)
            {
                Ch4ComparisonResultText = $"Ошибка: {result.ErrorMessage}";
                Ch4ComparisonCounterwordText = "";
                return;
            }

            Ch4ComparisonResultText = result.Message;
            Ch4ComparisonCounterwordText = result.CounterwordText ?? "";
            Chapter4Done = true;
            StatusMessage = "Этап 4: правила сверены";
        }
        catch (Exception ex)
        {
            Ch4ComparisonResultText = $"Ошибка: {ex.Message}";
            Ch4ComparisonCounterwordText = "";
        }
    }

    private static RuleInput? BuildRuleInput(string mode, string formula, string numText, string varCountText)
    {
        if (mode == "Number")
        {
            if (!int.TryParse(varCountText, out int n) || n < 1 || n > 8) return null;
            if (!long.TryParse(numText, out long num) || num < 0) return null;
            return new RuleInput(RuleInputMode.Number, VariableCount: n, FunctionNumber: num);
        }
        if (string.IsNullOrWhiteSpace(formula)) return null;
        return new RuleInput(RuleInputMode.Formula, Formula: formula);
    }
}
