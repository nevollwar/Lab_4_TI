using System.Collections.ObjectModel;
using PaymentApp.Domain;
using WpEngine.Core.Loops;
using WpEngine.UI.Integration;

namespace WpEngine.UI.ViewModels;

public sealed record BankAccountCardItem(
    string Number,
    string Owner,
    string BalanceText,
    string AccountType,
    string LimitInfo,
    bool HasLimit,
    string GradientStart,
    string GradientEnd,
    int ActionOperationIndex,
    string ActionLabel);

public sealed record RecentTxItem(
    string TimeText,
    string RouteText,
    string AmountText,
    bool IsLarge);

public sealed class LegendHubViewModel : ViewModelBase
{
    private decimal _totalBalance;
    private int _transactionsCount;
    private int _largeTxCount;
    private string _todayText = DateTime.Now.ToString("dd.MM.yyyy");

    private string _lab2PresetTitle = "Перевод со счёта";
    private string _lab2StatusText = "Проверено";

    private string _lab3ModeText = "Крупные платежи > 5 000 ₽";
    private string _lab3ArraySummary = "6 операций";
    private string _lab3StatusText = "Готово";

    private string _lab4StatusText = "В разработке";
    private string _lab4FormulaSummary = "(p ∨ q) → r";
    private bool _lab4Attached;

    public ObservableCollection<BankAccountCardItem> AccountCards { get; } = new();
    public ObservableCollection<RecentTxItem> RecentTransactions { get; } = new();

    public decimal TotalBalance { get => _totalBalance; private set => SetProperty(ref _totalBalance, value); }
    public string TotalBalanceText => $"{TotalBalance:N2} ₽";

    public int TransactionsCount { get => _transactionsCount; private set => SetProperty(ref _transactionsCount, value); }
    public int LargeTxCount { get => _largeTxCount; private set => SetProperty(ref _largeTxCount, value); }
    public bool HasTransactions => TransactionsCount > 0;
    public bool IsTransactionsEmpty => TransactionsCount == 0;
    public string TodayText => _todayText;

    public string Lab2PresetTitle { get => _lab2PresetTitle; private set => SetProperty(ref _lab2PresetTitle, value); }
    public string Lab2StatusText { get => _lab2StatusText; private set => SetProperty(ref _lab2StatusText, value); }

    public string Lab3ModeText { get => _lab3ModeText; private set => SetProperty(ref _lab3ModeText, value); }
    public string Lab3ArraySummary { get => _lab3ArraySummary; private set => SetProperty(ref _lab3ArraySummary, value); }
    public string Lab3StatusText { get => _lab3StatusText; private set => SetProperty(ref _lab3StatusText, value); }

    public string Lab4StatusText { get => _lab4StatusText; private set => SetProperty(ref _lab4StatusText, value); }
    public string Lab4FormulaSummary { get => _lab4FormulaSummary; private set => SetProperty(ref _lab4FormulaSummary, value); }
    public bool Lab4Attached { get => _lab4Attached; private set => SetProperty(ref _lab4Attached, value); }

    public void RefreshFromBank(Bank bank)
    {
        TotalBalance = bank.TotalBalance;
        OnPropertyChanged(nameof(TotalBalanceText));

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
                    LimitInfo: $"Разовый до {dla.SingleDepositLimit:N0} ₽ · остаток дня {dla.DailyLimitRemaining:N0} ₽",
                    HasLimit: true,
                    GradientStart: "#0F766E",
                    GradientEnd: "#115E59",
                    ActionOperationIndex: 1,
                    ActionLabel: "Пополнить"));
            }
            else if (idx == 0)
            {
                AccountCards.Add(new BankAccountCardItem(
                    Number: acc.Number,
                    Owner: acc.Owner,
                    BalanceText: $"{acc.Balance:N2} ₽",
                    AccountType: "Основной расчётный счёт",
                    LimitInfo: "Инвариант баланса при переводах",
                    HasLimit: false,
                    GradientStart: "#0B57D0",
                    GradientEnd: "#0842A0",
                    ActionOperationIndex: 0,
                    ActionLabel: "Перевести"));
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
                    ActionLabel: "Оплатить услугу"));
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

                foreach (var tx in persisted.Take(8))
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

                foreach (var tx in bank.Journal.Reverse().Take(8))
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
    }

    public void RefreshFromWp(MainViewModel wpVm)
    {
        Lab2PresetTitle = wpVm.SelectedPreset?.Title ?? "Пользовательский код";
        Lab2StatusText = wpVm.HasResult ? "Проверено" : "Ожидание";
    }

    public void RefreshFromLoops(LoopPanelViewModel loopsVm)
    {
        Lab3ModeText = loopsVm.SelectedMode switch
        {
            LoopMode.PrefixSum => "Оборот за день (PrefixSum)",
            LoopMode.CountGreaterThan => $"Финмониторинг > {loopsVm.Threshold:N0} ₽",
            LoopMode.PrefixMax => "Пиковый платёж (PrefixMax)",
            _ => "Аудит смены"
        };

        Lab3ArraySummary = $"Выборка: {loopsVm.Array.Count} операций";
        Lab3StatusText = loopsVm.PostHeld ? "Сверено" : "Готово";
    }

    public void RefreshFromLab4(Lab4StatusSnapshot status)
    {
        Lab4Attached = status.IsModuleAttached;
        Lab4FormulaSummary = status.FormulaSummary;
        Lab4StatusText = status.IsModuleAttached
            ? (status.IsEquivalenceVerified ? "Проверено" : "Подключён")
            : "В разработке";
    }
}
