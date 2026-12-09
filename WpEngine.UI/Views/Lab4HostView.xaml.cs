using System.Windows;
using System.Windows.Controls;
using WpEngine.UI.Integration;

namespace WpEngine.UI.Views;

public partial class Lab4HostView : UserControl, ILab4Module
{
    private ILab4Module? _realModule;

    public event Action? StateUpdated;
    public event Action<int>? NavigateToLabRequested;

    public Lab4StatusSnapshot Status => _realModule?.Status ?? new Lab4StatusSnapshot(
        IsModuleAttached: false,
        ActiveTabTitle: "В разработке",
        FormulaSummary: "Модуль ЛР-4 не подключён",
        IsEquivalenceVerified: false);

    public Lab4HostView()
    {
        InitializeComponent();
    }

    public void AttachModule(UIElement moduleView, ILab4Module? moduleAdapter = null)
    {
        if (_realModule != null)
            _realModule.StateUpdated -= OnRealModuleStateUpdated;

        _realModule = moduleAdapter;
        if (_realModule != null)
            _realModule.StateUpdated += OnRealModuleStateUpdated;

        RealModuleContainer.Content = moduleView;
        RealModuleContainer.Visibility = Visibility.Visible;
        PlaceholderRoot.Visibility = Visibility.Collapsed;

        StateUpdated?.Invoke();
    }

    public void SelectPreset(string presetKey)
    {
        _realModule?.SelectPreset(presetKey);
        StateUpdated?.Invoke();
    }

    private void OnRealModuleStateUpdated() => StateUpdated?.Invoke();

    private void BackToLab5_Click(object sender, RoutedEventArgs e) => NavigateToLabRequested?.Invoke(0);
}
