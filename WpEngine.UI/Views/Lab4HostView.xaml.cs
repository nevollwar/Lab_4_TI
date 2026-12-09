using System.Windows;
using System.Windows.Controls;
using WpEngine.UI.Integration;
using WpEngine.UI.Views.Lab4;

namespace WpEngine.UI.Views;

public partial class Lab4HostView : UserControl, ILab4Module
{
    private ILab4Module? _realModule;
    private readonly Lab4WorkbenchAdapter _adapter;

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
        _adapter = new Lab4WorkbenchAdapter(Workbench);
        AttachModule(Workbench, _adapter);
    }

    public void AttachModule(UIElement moduleView, ILab4Module? moduleAdapter = null)
    {
        if (_realModule != null)
            _realModule.StateUpdated -= OnRealModuleStateUpdated;

        _realModule = moduleAdapter;
        if (_realModule != null)
            _realModule.StateUpdated += OnRealModuleStateUpdated;

        if (!ReferenceEquals(moduleView, Workbench))
            throw new ArgumentException("Lab4HostView accepts the integrated workbench view.", nameof(moduleView));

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

internal sealed class Lab4WorkbenchAdapter : ILab4Module
{
    private readonly Lab4WorkbenchView _view;
    public Lab4WorkbenchAdapter(Lab4WorkbenchView view) => _view = view;
    private Lab4WorkbenchViewModel Model => (Lab4WorkbenchViewModel)_view.DataContext;
    public Lab4StatusSnapshot Status => new(true, "Булева логика", "Таблица, ДНФ и КНФ", false);
    public event Action? StateUpdated;
    public void SelectPreset(string presetKey) { Model.SelectPreset(presetKey); StateUpdated?.Invoke(); }
}
