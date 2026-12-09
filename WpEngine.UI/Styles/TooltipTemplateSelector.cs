using System.Windows;
using System.Windows.Controls;

namespace WpEngine.UI.Styles;

public sealed class TooltipTemplateSelector : DataTemplateSelector
{
    public DataTemplate? TextTemplate { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container) =>
        item is string ? TextTemplate : null;
}
