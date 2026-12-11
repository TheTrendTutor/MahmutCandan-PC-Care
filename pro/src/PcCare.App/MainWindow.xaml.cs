using System.Windows;
using System.Windows.Controls;
using PcCare.Core;

namespace PcCare.App;

public partial class MainWindow : Window
{
    public AppState State { get; } = new();
    readonly List<(string key, Func<UIElement> make)> _pages;
    readonly Dictionary<int, UIElement> _cache = new();

    public MainWindow()
    {
        InitializeComponent();
        _pages = new()
        {
            ("home", () => new DashboardPage(State, Navigate)),
            ("pc", () => new ComputerPage(State)),
            ("live", () => new LivePage()),
            ("tools", () => new ToolsPage()),
            ("about", () => new AboutPage()),
        };
        foreach (var p in _pages) Nav.Items.Add(new ListBoxItem { Content = Loc.T("nav." + p.key) });
        Foot.Text = "v2.0 alpha · " + Loc.T("app.foot");
        Nav.SelectedIndex = 0;
    }

    public int PageCount => _pages.Count;
    public string PageKey(int i) => _pages[i].key;

    public void Navigate(int index)
    {
        if (index < 0 || index >= _pages.Count) return;
        if (Nav.SelectedIndex != index) { Nav.SelectedIndex = index; return; }
        if (!_cache.TryGetValue(index, out var page)) { page = _pages[index].make(); _cache[index] = page; }
        Host.Content = page;
    }

    void Nav_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Nav.SelectedIndex >= 0) Navigate(Nav.SelectedIndex);
    }
}
