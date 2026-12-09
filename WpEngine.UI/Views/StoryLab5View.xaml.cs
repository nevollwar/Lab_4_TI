using System.Windows;
using System.Windows.Controls;
using WpEngine.UI.ViewModels;

namespace WpEngine.UI.Views;

public partial class StoryLab5View : UserControl
{
    public StoryLab5ViewModel ViewModel { get; } = new();
    public event Action? OpenAntifraudRequested;

    public StoryLab5View()
    {
        InitializeComponent();
        DataContext = ViewModel;
    }

    private void CardAction_Click(object sender, RoutedEventArgs e)
    {
        int opIndex = sender is Button btn && btn.Tag is int idx ? idx : 0;
        ViewModel.FocusChapter1Operation(opIndex);
    }

    private void OpenAntifraud_Click(object sender, RoutedEventArgs e)
    {
        // Переключаем на 4-й этап (Проверка правил)
        ViewModel.ActiveChapter = 4;
    }

    private void PresetCashback_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ApplyCh4PresetCashback();
    }

    private void PresetConfirmation_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ApplyCh4PresetConfirmation();
    }

    private void PresetAntifraudError_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ApplyCh4PresetAntifraudError();
    }
}