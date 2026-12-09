using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PaymentApp.Domain;
using WpEngine.Core.Loops;
using WpEngine.UI.Integration;
using WpEngine.UI.ViewModels;

namespace WpEngine.UI;

public partial class MainWindow : Window
{
    private readonly PersistentBank _sharedBank;
    private int _activeLabIndex;

    public MainWindow()
    {
        InitializeComponent();

        _sharedBank = PersistentBank.Create("payment.db");
        StoryView.ViewModel.AttachBank(_sharedBank);
        PaymentView.AttachBank(_sharedBank);
        LoopsViewControl.AttachBank(_sharedBank);

        // Живая синхронизация состояния между всеми модулями
        _sharedBank.TransactionsChanged += OnBankStateChanged;
        StoryView.ViewModel.ProgressChanged += UpdateStoryProgressBadges;

        // Переходы между отдельными вкладками ЛР-1 — ЛР-4
        PaymentView.OpenInWpRequested += () => JumpToWpPreset(0);
        PaymentView.OpenInLoopsRequested += JumpFromBankToLoops;
        WpView.OpenInLab4Requested += () => JumpToLab4WithPreset(Lab4PresetKeys.TariffEquivalence);
        LoopsViewControl.OpenInLab4Requested += () => JumpToLab4WithPreset(Lab4PresetKeys.AntifraudImplication);
        StoryView.OpenAntifraudRequested += () => JumpToLab4WithPreset(Lab4PresetKeys.AntifraudImplication);
        Lab4Host.NavigateToLabRequested += NavigateToSection;

        SelectLab(0);
        RefreshBankBadges();
        UpdateStoryProgressBadges();
    }

    private void OnBankStateChanged()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(RefreshBankBadges);
            return;
        }
        RefreshBankBadges();
    }

    private void RefreshBankBadges()
    {
        StoryView.ViewModel.RefreshFromBank(_sharedBank);
        SidebarTotalBalanceText.Text = StoryView.ViewModel.TotalBalanceText;
        SidebarTxCountText.Text = $"payment.db · {StoryView.ViewModel.TransactionsCount} оп.";
    }

    private void UpdateStoryProgressBadges()
    {
        var vm = StoryView.ViewModel;
        SidebarStoryProgressText.Text = $"{vm.CompletedCount}/4";

        bool done = vm.IsAllDone;
        SidebarStoryProgressBadge.Background = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString(done ? "#CEEAD6" : "#E8F0FE"));
        SidebarStoryProgressText.Foreground = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString(done ? "#137333" : "#0B57D0"));

        NavCheckLab1.Visibility = vm.Chapter1Done ? Visibility.Visible : Visibility.Collapsed;
        NavCheckLab2.Visibility = vm.Chapter2Done ? Visibility.Visible : Visibility.Collapsed;
        NavCheckLab3.Visibility = vm.Chapter3Done ? Visibility.Visible : Visibility.Collapsed;
        NavCheckLab4.Visibility = vm.Chapter4Done ? Visibility.Visible : Visibility.Collapsed;
    }

    private void NavigateToSection(int index)
    {
        switch (index)
        {
            case 0: TabStory.IsChecked = true; break;
            case 1: TabLab1.IsChecked = true; break;
            case 2: TabLab2.IsChecked = true; break;
            case 3: TabLab3.IsChecked = true; break;
            case 4: TabLab4.IsChecked = true; break;
        }
    }

    private void JumpToWpPreset(int presetIndex)
    {
        NavigateToSection(2);
        if (presetIndex >= 0 && presetIndex < WpView.ViewModel.Presets.Count)
        {
            var preset = WpView.ViewModel.Presets[presetIndex];
            if (WpView.ViewModel.SelectPresetCommand.CanExecute(preset))
                WpView.ViewModel.SelectPresetCommand.Execute(preset);
        }
    }

    private void JumpFromBankToLoops()
    {
        NavigateToSection(3);
        if (LoopsViewControl.DataContext is LoopPanelViewModel loopsVm)
        {
            loopsVm.SelectedMode = LoopMode.CountGreaterThan;
            if (loopsVm.LoadFromLab1Command.CanExecute(null))
                loopsVm.LoadFromLab1Command.Execute(null);
        }
    }

    private void JumpToLab4WithPreset(string presetKey)
    {
        Lab4Host.SelectPreset(presetKey);
        NavigateToSection(4);
    }

    private void HeaderAction_Click(object sender, RoutedEventArgs e)
    {
        if (_activeLabIndex == 0)
        {
            // Остаёмся внутри ЛР-5 и открываем платёж в Главе 1
            StoryView.ViewModel.FocusChapter1Operation(0);
        }
        else
        {
            NavigateToSection(0);
        }
    }

    private void SidebarAuditButton_Click(object sender, RoutedEventArgs e)
    {
        if (_activeLabIndex == 0)
        {
            // Остаёмся внутри ЛР-5 и открываем аудит смены в Главе 3
            StoryView.ViewModel.ActiveChapter = 3;
        }
        else
        {
            JumpFromBankToLoops();
        }
    }

    private void LabTab_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && int.TryParse(rb.Tag?.ToString(), out int index))
            SelectLab(index);
    }

    private void SelectLab(int index)
    {
        _activeLabIndex = index;

        if (StoryView == null || PaymentView == null || WpView == null || LoopsViewControl == null || Lab4Host == null)
            return;

        StoryView.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
        PaymentView.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
        WpView.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;
        LoopsViewControl.Visibility = index == 3 ? Visibility.Visible : Visibility.Collapsed;
        Lab4Host.Visibility = index == 4 ? Visibility.Visible : Visibility.Collapsed;

        (HeaderSectionTitle.Text, HeaderSectionSubtitle.Text, Title) = index switch
        {
            0 => ("ЛР-5 · Операция «Ночная смена»", "· сквозной сюжет верификации ТверьБанка (всё внутри ЛР-5)", "ТверьБанк — ЛР-5: операция «Ночная смена»"),
            1 => ("ЛР-1 · Платежи и переводы", "· выполнение операций с контролем контрактов Pre/Post и SQLite", "ТверьБанк — ЛР-1: платежи"),
            2 => ("ЛР-2 · Калькулятор wp", "· вывод слабейшего предусловия, Def и триад Хоара", "ТверьБанк — ЛР-2: калькулятор wp"),
            3 => ("ЛР-3 · Верификатор циклов", "· аудит журнала транзакций, инвариант Inv и вариант t", "ТверьБанк — ЛР-3: циклы"),
            4 => ("ЛР-4. Правила операций", "Аудит ночной смены", "ТверьБанк. ЛР-4. Правила операций"),
            _ => ("ТверьБанк", string.Empty, "ТверьБанк — платёжная система")
        };

        HeaderActionButton.Content = index == 0 ? "+ Новый платёж" : "← К сюжету ЛР-5";

        if (index == 0)
            RefreshBankBadges();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control)
            return;

        switch (e.Key)
        {
            case Key.D0:
            case Key.NumPad0:
            case Key.D5:
            case Key.NumPad5:
                TabStory.IsChecked = true;
                e.Handled = true;
                break;
            case Key.D1:
            case Key.NumPad1:
                TabLab1.IsChecked = true;
                e.Handled = true;
                break;
            case Key.D2:
            case Key.NumPad2:
                TabLab2.IsChecked = true;
                e.Handled = true;
                break;
            case Key.D3:
            case Key.NumPad3:
                TabLab3.IsChecked = true;
                e.Handled = true;
                break;
            case Key.D4:
            case Key.NumPad4:
                TabLab4.IsChecked = true;
                e.Handled = true;
                break;
            case Key.R:
            case Key.Return:
                if (_activeLabIndex == 2 && WpView.ViewModel.CalculateCommand.CanExecute(null))
                {
                    WpView.ViewModel.CalculateCommand.Execute(null);
                    e.Handled = true;
                }
                break;
            case Key.S:
                if (_activeLabIndex == 2 && WpView.ViewModel.ExportReportCommand.CanExecute(null))
                {
                    WpView.ViewModel.ExportReportCommand.Execute(null);
                    e.Handled = true;
                }
                break;
        }
    }
}
