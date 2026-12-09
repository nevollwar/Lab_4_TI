using System.Windows;
using System.Windows.Controls;
using WpEngine.UI.Integration;
using WpEngine.UI.ViewModels;

namespace WpEngine.UI.Views;

public partial class LegendHubView : UserControl
{
    public LegendHubViewModel ViewModel { get; } = new();

    public event Action<int>? NavigateToLabRequested;
    public event Action<int>? OpenPaymentOperationRequested;
    public event Action? QuickDbToLoopsRequested;
    public event Action<string>? QuickLab4PresetRequested;

    public LegendHubView()
    {
        InitializeComponent();
        DataContext = ViewModel;
    }

    private void QuickTransfer_Click(object sender, RoutedEventArgs e) => OpenPaymentOperationRequested?.Invoke(0);
    private void QuickDeposit_Click(object sender, RoutedEventArgs e) => OpenPaymentOperationRequested?.Invoke(1);
    private void QuickService_Click(object sender, RoutedEventArgs e) => OpenPaymentOperationRequested?.Invoke(2);

    private void CardAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is int opIndex)
        {
            OpenPaymentOperationRequested?.Invoke(opIndex);
        }
        else
        {
            OpenPaymentOperationRequested?.Invoke(0);
        }
    }

    private void QuickDbToLoops_Click(object sender, RoutedEventArgs e) => QuickDbToLoopsRequested?.Invoke();
    private void OpenLab2_Click(object sender, RoutedEventArgs e) => NavigateToLabRequested?.Invoke(2);
    private void OpenLab3_Click(object sender, RoutedEventArgs e) => NavigateToLabRequested?.Invoke(3);
    private void OpenLab4_Click(object sender, RoutedEventArgs e) => QuickLab4PresetRequested?.Invoke(Lab4PresetKeys.AntifraudImplication);
}
