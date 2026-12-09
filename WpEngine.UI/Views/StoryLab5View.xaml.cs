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

    /// <summary>
    /// Кнопка на карточке счёта открывает нужную операцию прямо внутри Главы 1 ЛР-5 (без выхода из ЛР-5).
    /// </summary>
    private void CardAction_Click(object sender, RoutedEventArgs e)
    {
        int opIndex = sender is Button btn && btn.Tag is int idx ? idx : 0;
        ViewModel.FocusChapter1Operation(opIndex);
    }

    private void OpenAntifraud_Click(object sender, RoutedEventArgs e) => OpenAntifraudRequested?.Invoke();
}
