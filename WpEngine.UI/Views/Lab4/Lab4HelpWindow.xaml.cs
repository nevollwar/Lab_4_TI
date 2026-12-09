using System.Windows;

namespace WpEngine.UI.Views.Lab4;

public partial class Lab4HelpWindow : Window
{
    public Lab4HelpWindow()
    {
        InitializeComponent();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
