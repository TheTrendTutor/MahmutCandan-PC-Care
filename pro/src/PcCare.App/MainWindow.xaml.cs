using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using PcCare.Core;

namespace PcCare.App;

/// <summary>A page that loads data in the background (used by the screenshot/test mode to wait for it).</summary>
public interface ILoadable
{
    Task LoadAsync();
    /// <summary>The load currently running (completed task when idle).</summary>
    Task Pending { get; }
    /// <summary>True when the last load failed outright.</summary>
    bool Failed { get; }
    /// <summary>Rows or cards currently on screen.</summary>
    int VisibleCount { get; }
}

public partial class MainWindow : Window
{
    public AppState State { get; } = new();
    sealed record PageDef(string Key, string Group, string Icon, Func<UIElement> Make);
    readonly List<PageDef> _pages;
    readonly Dictionary<int, UIElement> _cache = new();
    int _current = -1;

    // Simple line icons (24x24 path data).
    static readonly Dictionary<string, string> Icons = new()
    {
        ["home"] = "M3 10 L12 3 L21 10 V21 H14 V14 H10 V21 H3 Z",
        ["cpu"] = "M7 7 H17 V17 H7 Z M9 1 V7 M15 1 V7 M9 17 V23 M15 17 V23 M1 9 H7 M1 15 H7 M17 9 H23 M17 15 H23",
        ["activity"] = "M2 12 H7 L10 5 L14 19 L17 12 H22",
        ["update"] = "M20 8 A9 9 0 0 0 4 7 M4 3 V8 H9 M4 16 A9 9 0 0 0 20 17 M20 21 V16 H15",
        ["shield"] = "M12 2 L3 6 V12 C3 17 8 20 12 22 C16 20 21 17 21 12 V6 Z M8 12 L11 15 L16 9",
        ["tools"] = "M14 6 L6 14 L3 19 L5 21 L10 18 L18 10 M14 6 L15 2 L20 3 L21 8 L17 9",
        ["battery"] = "M2 7 H19 V17 H2 Z M22 10 V14 M6 10 V14 M10 10 V14",
        ["disk"] = "M3 5 H21 V19 H3 Z M3 14 H21 M7 17 H8",
        ["box"] = "M3 7 L12 2 L21 7 V17 L12 22 L3 17 Z M3 7 L12 12 L21 7 M12 12 V22",
        ["wifi"] = "M2 9 C8 3 16 3 22 9 M5 13 C9 9 15 9 19 13 M9 17 C11 15 13 15 15 17 M12 20 H12.5",
        ["info"] = "M12 3 A9 9 0 1 0 12 21 A9 9 0 1 0 12 3 M12 11 V17 M12 7 V8",
        ["play"] = "M6 4 L19 12 L6 20 Z",
        ["pulse"] = "M3 12 H8 L10 5 L14 19 L16 12 H21",
        ["clock"] = "M12 3 A9 9 0 1 0 12 21 A9 9 0 1 0 12 3 M12 7 V12 L15 14",
        ["chip"] = "M5 5 H19 V19 H5 Z M9 9 H15 V15 H9 Z",
    };

    public MainWindow()
    {
        InitializeComponent();
        _pages = new()
        {
            new("home", "g.general", "home", () => new DashboardPage(State, NavigateKey)),
            new("pc", "g.general", "cpu", () => new ComputerPage(State)),
            new("updates", "g.updates", "update", () => new UpdatePage(NavigateKey, AskWingetAgreement)),
            new("drivers", "g.updates", "chip", () => new TablePage("nav.drivers", "sub.drivers", DriverInventory.Columns, new[] { 2.6, 1.1, 1.4, 1.3, 1.1, 0.7, 1.0 }, DriverInventory.Scan, autoLoad: true)),
            new("software", "g.updates", "box", () => new TablePage("nav.software", "sub.software", InstalledPrograms.Columns, new[] { 3.0, 1.2, 1.8, 0.9, 0.8, 1.0, 0.7 }, InstalledPrograms.Scan, autoLoad: true)),
            new("startup", "g.updates", "play", () => new TablePage("nav.startup", "sub.startup", StartupItems.Columns, new[] { 2.0, 0.7, 3.6, 2.4, 0.9 }, StartupItems.Scan, autoLoad: true)),
            new("live", "g.hardware", "activity", () => new LivePage()),
            new("energy", "g.hardware", "battery", () => new SectionsPage("nav.energy", "sub.energy", Modules.EnergySections)),
            new("storage", "g.hardware", "disk", () => new SectionsPage("nav.storage", "sub.storage", Modules.StorageSections)),
            new("network", "g.hardware", "wifi", () => new SectionsPage("nav.network", "sub.network", Modules.NetworkSections)),
            new("security", "g.control", "shield", () => new SectionsPage("nav.security", "sub.security", Modules.SecuritySections)),
            new("stability", "g.control", "pulse", () => new TablePage("nav.stability", "sub.stability", StabilityHistory.Columns, new[] { 1.1, 2.0, 2.2, 3.2 }, StabilityHistory.Scan, autoLoad: true)),
            new("tools", "g.control", "tools", () => new ToolsPage()),
            new("history", "g.manage", "clock", () => new TablePage("nav.history", "sub.history", HistoryView.Columns, new[] { 1.2, 1.3, 1.8, 0.9, 0.9, 1.1, 0.7, 2.6 }, () => HistoryView.Build(Services.History), autoLoad: true)),
            new("about", "g.manage", "info", () => new AboutPage()),
        };
        BuildNav();
        Navigate(0);
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnSystemPreferenceChanged;
        Closed += (_, _) =>
        {
            Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnSystemPreferenceChanged;
            State.Cancel();
            DisposePages();
        };
    }

    bool _lastLight = Theme.IsLight;
    /// <summary>"Follow Windows" really follows: when Windows switches between light and dark, so does the app.</summary>
    void OnSystemPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (Theme.Mode != "system") return;
        Dispatcher.BeginInvoke(() =>
        {
            if (Theme.IsLight == _lastLight) return;
            _lastLight = Theme.IsLight;
            Theme.Apply(); Rebuild();
        });
    }

    bool _askedWinget;
    /// <summary>Asked once per session before the first update scan. Only a Yes is remembered.</summary>
    void AskWingetAgreement()
    {
        if (Theme.WingetConsent == true || _askedWinget) return;
        _askedWinget = true;
        if (Dialogs.Confirm(Loc.T("upd.consentTitle"), Loc.T("upd.consent"))) { Theme.WingetConsent = true; ShowSaveResult(Theme.Save()); }
    }

    void ShowSaveResult(string? error)
    {
        if (error is null) return;
        Foot.Text = $"{Loc.T("ui.settingsFail")}: {error}"; Foot.Foreground = (Brush)FindResource("Red");
    }

    /// <summary>Every page ever created, weakly held: the stress test counts how many are still alive.</summary>
    readonly List<WeakReference> _everCreated = new();
    public int LivePageObjects { get { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); return _everCreated.Count(r => r.IsAlive); } }
    public int PagesCreated => _everCreated.Count;

    void DisposePages()
    {
        foreach (var page in _cache.Values) (page as IDisposable)?.Dispose();
        _cache.Clear();
    }

    public int PageCount => _pages.Count;
    public string PageKey(int i) => _pages[i].Key;
    public UIElement? CurrentPage => _cache.TryGetValue(_current, out var p) ? p : null;
    public UIElement? PageAt(int i) => _cache.TryGetValue(i, out var p) ? p : null;

    void BuildNav()
    {
        Nav.Items.Clear();
        string? group = null;
        for (int i = 0; i < _pages.Count; i++)
        {
            var p = _pages[i];
            if (p.Group != group)
            {
                group = p.Group;
                Nav.Items.Add(new ListBoxItem { Content = Loc.T(group), Style = (Style)FindResource("NavHeader") });
            }
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            try
            {
                var icon = new System.Windows.Shapes.Path { Data = Geometry.Parse(Icons[p.Icon]), StrokeThickness = 1.6, Width = 19, Height = 19, Stretch = Stretch.Uniform, Margin = new Thickness(0, 0, 10, 0), StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                icon.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, new Binding("Foreground") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(ListBoxItem), 1) });
                row.Children.Add(icon);
            }
            catch { /* an icon must never break navigation */ }
            row.Children.Add(new TextBlock { Text = Loc.T("nav." + p.Key), VerticalAlignment = VerticalAlignment.Center });
            var item = new ListBoxItem { Content = row, Tag = i, Style = (Style)FindResource("NavItem") };
            System.Windows.Automation.AutomationProperties.SetName(item, Loc.T("nav." + p.Key));
            Nav.Items.Add(item);
        }
        Foot.Text = "v" + BuildInfo.Version + " · " + Loc.T("app.foot");
        Foot.Foreground = (Brush)FindResource("Muted");
        SearchHint.Text = Loc.T("ui.search");
        LangBtn.Content = Loc.Lang == "tr" ? "EN" : "TR";
        ThemeBtn.Content = $"{Loc.T("ui.theme")}: {Loc.T("theme." + Theme.Mode)}";
        System.Windows.Automation.AutomationProperties.SetName(Search, Loc.T("ui.search"));
    }

    ListBoxItem? ItemFor(int index) => Nav.Items.OfType<ListBoxItem>().FirstOrDefault(x => x.Tag is int t && t == index);

    public void NavigateKey(string key) { int i = _pages.FindIndex(p => p.Key == key); if (i >= 0) Navigate(i); }

    public void Navigate(int index)
    {
        if (index < 0 || index >= _pages.Count) return;
        var item = ItemFor(index);
        if (item is not null && !ReferenceEquals(Nav.SelectedItem, item)) { Nav.SelectedItem = item; return; }
        if (!_cache.TryGetValue(index, out var page)) { page = _pages[index].Make(); _cache[index] = page; _everCreated.Add(new WeakReference(page)); }
        _current = index;
        Host.Content = page;
    }

    void Nav_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Nav.SelectedItem is ListBoxItem { Tag: int i }) Navigate(i);
    }

    /// <summary>Rebuilds menu and pages after a theme or language change (analysis results are kept).</summary>
    void Rebuild()
    {
        int keep = Math.Max(0, _current);
        DisposePages();   // old pages stop listening and stop their timers before they are dropped
        _current = -1;
        Host.Content = null;
        Nav.SelectedItem = null;
        BuildNav();
        Navigate(keep);
    }

    void Theme_Click(object sender, RoutedEventArgs e) => SwitchTheme();
    void Lang_Click(object sender, RoutedEventArgs e) => SwitchLanguage();

    public void SwitchTheme() { Theme.Mode = Theme.Next(); _lastLight = Theme.IsLight; Theme.Apply(); var err = Theme.Save(); Rebuild(); ShowSaveResult(err); }
    public void SwitchLanguage() { Loc.Lang = Loc.Lang == "tr" ? "en" : "tr"; var err = Theme.Save(); Rebuild(); ShowSaveResult(err); _ = State.AnalyseAsync(); }

    // ---- search: filters the menu; Enter opens the first match
    bool Matches(PageDef p, string q)
    {
        if (Loc.T("nav." + p.Key).Contains(q, StringComparison.CurrentCultureIgnoreCase)) return true;
        if (Loc.T("kw." + p.Key).Contains(q, StringComparison.CurrentCultureIgnoreCase)) return true;
        return p.Key == "tools" && WindowsTools.All.Any(t => t.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase));
    }

    void Search_TextChanged(object sender, TextChangedEventArgs e)
    {
        var q = Search.Text.Trim();
        SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var item in Nav.Items.OfType<ListBoxItem>())
        {
            if (item.Tag is int i) item.Visibility = q.Length == 0 || Matches(_pages[i], q) ? Visibility.Visible : Visibility.Collapsed;
            else item.Visibility = q.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    void Search_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Search.Clear(); e.Handled = true; }
        else if (e.Key == Key.Enter)
        {
            var first = Nav.Items.OfType<ListBoxItem>().FirstOrDefault(x => x.Tag is int && x.Visibility == Visibility.Visible);
            if (first?.Tag is int i) { Search.Clear(); Navigate(i); }
            e.Handled = true;
        }
    }
}
