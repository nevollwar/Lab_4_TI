using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace WpEngine.UI.Views.Lab4;

public partial class Lab4WorkbenchView : UserControl
{
    public Lab4WorkbenchView()
    {
        InitializeComponent();
    }

    private void HelpButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Lab4HelpWindow { Owner = Window.GetWindow(this) };
        dialog.ShowDialog();
    }

    private void Number_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !IsNumericInput((TextBox)sender, e.Text);
    }

    private void Number_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetData(DataFormats.UnicodeText) is not string text ||
            !IsNumericInput((TextBox)sender, text))
        {
            e.CancelCommand();
        }
    }

    private static bool IsNumericInput(TextBox box, string input) =>
        input.Length > 0 &&
        input.All(char.IsAsciiDigit) &&
        input.Length <= box.MaxLength - (box.Text.Length - box.SelectionLength);

    private void TruthTable_Loaded(object sender, RoutedEventArgs e) =>
        UpdateTruthTableColumns((DataGrid)sender);

    private void TruthTable_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        var grid = (DataGrid)sender;
        if (grid.IsLoaded)
            UpdateTruthTableColumns(grid);
    }

    private static void UpdateTruthTableColumns(DataGrid grid)
    {
        grid.Columns.Clear();
        if (grid.DataContext is not FunctionResultViewModel result)
            return;

        var bitStyle = (Style)grid.FindResource("Lab4TruthBit");
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "№",
            Width = 48,
            Binding = new Binding(nameof(TruthTableDisplayRow.Index)),
            ElementStyle = bitStyle
        });

        for (int i = 0; i < result.Variables.Count; i++)
        {
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = result.Variables[i],
                Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                MinWidth = 48,
                Binding = new Binding($"Values[{i}]"),
                ElementStyle = bitStyle
            });
        }

        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "f",
            Width = new DataGridLength(1, DataGridLengthUnitType.Star),
            MinWidth = 52,
            Binding = new Binding(nameof(TruthTableDisplayRow.Result)),
            ElementStyle = (Style)grid.FindResource("Lab4TruthResult"),
            CellStyle = (Style)grid.FindResource("Lab4TruthResultCell"),
            HeaderStyle = (Style)grid.FindResource("Lab4TruthResultHeader")
        });
    }
}
