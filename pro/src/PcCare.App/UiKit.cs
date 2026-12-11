using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace PcCare.App;

/// <summary>Small helpers so pages are built consistently in code.</summary>
internal static class Ui
{
    public static Brush B(string key) => (Brush)Application.Current.Resources[key];

    public static TextBlock Text(string text, double size = 14, string brush = "Text", bool bold = false, bool wrap = true) => new()
    {
        Text = text, FontSize = size, Foreground = B(brush), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap, TextTrimming = wrap ? TextTrimming.None : TextTrimming.CharacterEllipsis
    };

    public static Border Card(UIElement child, Thickness? margin = null) => new()
    {
        Background = B("Panel"), BorderBrush = B("Line"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14),
        Padding = new Thickness(20), Margin = margin ?? new Thickness(0), Child = child
    };

    public static Button Btn(string text, bool primary = false)
    {
        var b = new Button { Content = text, Style = (Style)Application.Current.Resources[primary ? "BtnPrimary" : "Btn"] };
        AutomationProperties.SetName(b, text);
        return b;
    }

    public static StackPanel Header(string title, string sub)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 18) };
        sp.Children.Add(Text(title, 27, "Text", true));
        var s = Text(sub, 14, "Muted"); s.Margin = new Thickness(0, 6, 0, 0);
        sp.Children.Add(s);
        return sp;
    }

    public static ScrollViewer Scroll(UIElement content) => new()
    {
        Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false
    };

    /// <summary>Uniform grid of equal columns with a gap.</summary>
    public static Grid Columns(double gap, params UIElement[] children)
    {
        var g = new Grid();
        for (int i = 0; i < children.Length; i++)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            if (children[i] is FrameworkElement fe) fe.Margin = new Thickness(i == 0 ? 0 : gap / 2, 0, i == children.Length - 1 ? 0 : gap / 2, 0);
            Grid.SetColumn(children[i], i);
            g.Children.Add(children[i]);
        }
        return g;
    }

    public static string ScoreBrush(int? v) => v is null ? "Muted" : v >= 85 ? "Mint" : v >= 65 ? "Warn" : "Red";
}
