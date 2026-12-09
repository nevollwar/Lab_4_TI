using System.Windows;
using System.Windows.Controls;
using PaymentApp.Domain;
using WpEngine.UI.ViewModels.Payment;

namespace WpEngine.UI.Views.Payment;

public partial class PaymentModuleView : UserControl
{
    public event Action? OpenInWpRequested;
    public event Action? OpenInLoopsRequested;

    public PaymentModuleView()
    {
        InitializeComponent();
    }

    public void AttachBank(Bank bank)
    {
        DataContext = new PaymentModuleViewModel(bank);
    }

    public void SelectOperation(int index)
    {
        if (DataContext is PaymentModuleViewModel vm &&
            index >= 0 && index < vm.Operations.Count)
        {
            vm.SelectedOperation = vm.Operations[index];
        }
    }

    private void OpenInWpButton_Click(object sender, RoutedEventArgs e) => OpenInWpRequested?.Invoke();

    private void OpenInLoopsButton_Click(object sender, RoutedEventArgs e) => OpenInLoopsRequested?.Invoke();

    private void ShowContractButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is PaymentModuleViewModel vm &&
            vm.SelectedOperation?.Contract is { } contract)
        {
            var window = new ContractWindow(contract)
            {
                Owner = Window.GetWindow(this)
            };
            window.ShowDialog();
        }
    }
}
