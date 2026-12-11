using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using PcCare.Core;

namespace PcCare.App;

/// <summary>Live CPU / memory / network cards. Shared by the dashboard and the live page.</summary>
internal sealed class LiveCards : IDisposable
{
    readonly TextBlock _cpu = Ui.Text("—", 26, "Text", true), _ram = Ui.Text("—", 26, "Text", true), _net = Ui.Text("—", 26, "Text", true);
    readonly TextBlock _ramSub = Ui.Text("", 12, "Muted"), _netSub = Ui.Text("", 12, "Muted"), _cpuSub = Ui.Text("", 12, "Muted");
    readonly Sparkline _cpuLine, _ramLine, _netLine;
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    public Grid View { get; }

    public LiveCards(double chartHeight)
    {
        _cpuLine = new Sparkline { Height = chartHeight, Stroke = Ui.B("Blue") };
        _ramLine = new Sparkline { Height = chartHeight, Stroke = Ui.B("Mint") };
        _netLine = new Sparkline { Height = chartHeight, Stroke = Ui.B("Warn"), Max = 0 };
        View = Ui.Columns(14, Make(Loc.T("live.cpu"), _cpu, _cpuSub, _cpuLine), Make(Loc.T("live.ram"), _ram, _ramSub, _ramLine), Make(Loc.T("live.net"), _net, _netSub, _netLine));
        _timer.Tick += OnTick;
        View.Loaded += OnLoaded;
        View.Unloaded += OnUnloaded;   // no background work while the page is not shown
    }

    void OnTick(object? sender, EventArgs e) => Sample();
    void OnLoaded(object sender, RoutedEventArgs e) { Sample(); _timer.Start(); }
    void OnUnloaded(object sender, RoutedEventArgs e) => _timer.Stop();

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= OnTick; View.Loaded -= OnLoaded; View.Unloaded -= OnUnloaded;
    }

    int _cpuMisses, _samples;

    static Border Make(string title, TextBlock big, TextBlock sub, Sparkline line)
    {
        var sp = new StackPanel();
        sp.Children.Add(Ui.Text(Loc.Upper(title), 11, "Muted"));
        big.Margin = new Thickness(0, 8, 0, 2);
        sp.Children.Add(big); sp.Children.Add(sub);
        line.Margin = new Thickness(0, 10, 0, 0);
        sp.Children.Add(line);
        return Ui.Card(sp);
    }

    static string Rate(double bytesPerSec)
    {
        double bits = bytesPerSec * 8;
        return bits >= 1e6 ? (bits / 1e6).ToString("0.0") + " Mbps" : (bits / 1e3).ToString("0") + " kbps";
    }

    /// <summary>A reading that fails is shown as such; the previous number is never left on screen as if it were current.</summary>
    void Sample()
    {
        _samples++;
        var cpu = Native.CpuPercent();
        if (cpu is not null) { _cpuMisses = 0; _cpu.Text = "%" + cpu.Value.ToString("0"); _cpu.Foreground = Ui.B("Text"); _cpuLine.Push(cpu.Value); }
        else if (_samples > 1 && ++_cpuMisses >= 2) { _cpu.Text = Loc.T("unknown"); _cpu.Foreground = Ui.B("Warn"); }
        else if (_samples == 1) _cpu.Text = "…";
        _cpuSub.Text = Environment.ProcessorCount + " " + (Loc.Lang == "tr" ? "mantıksal işlemci" : "logical processors");
        var mem = Native.Memory();
        if (mem is not null)
        {
            _ram.Text = "%" + mem.Value.percent.ToString("0"); _ram.Foreground = Ui.B("Text");
            _ramSub.Text = $"{Fmt.Bytes(mem.Value.used)} / {Fmt.Bytes(mem.Value.total)} {Loc.T("live.used")}";
            _ramLine.Push(mem.Value.percent);
        }
        else { _ram.Text = Loc.T("unknown"); _ram.Foreground = Ui.B("Warn"); _ramSub.Text = Loc.T("live.stale"); }
        var net = Native.NetworkRate();
        switch (net.State)
        {
            case Native.NetState.Ok:
                _net.Text = "↓ " + Rate(net.Down); _net.Foreground = Ui.B("Text");
                _netSub.Text = "↑ " + Rate(net.Up) + " " + Loc.T("live.up");
                _netLine.Push(net.Down);
                break;
            case Native.NetState.Measuring: _net.Text = "…"; _netSub.Text = Loc.T("live.measuring"); break;
            case Native.NetState.NoAdapter: _net.Text = "—"; _net.Foreground = Ui.B("Warn"); _netSub.Text = Loc.T("live.noNet"); break;
            default: _net.Text = Loc.T("unknown"); _net.Foreground = Ui.B("Warn"); _netSub.Text = Loc.T("live.stale"); break;
        }
    }
}

internal sealed class DashboardPage : UserControl, IDisposable
{
    readonly Action _onChanged;
    readonly LiveCards _live = new(34);
    readonly AppState _state;
    readonly Ring _ring = new() { Width = 142, Height = 142 };
    readonly TextBlock _status = Ui.Text("", 14, "Mint", true), _meta = Ui.Text("", 12, "Muted");
    readonly StackPanel _identity = new(), _findings = new();
    readonly Grid _scores = new();
    readonly Button _analyse = Ui.Btn(Loc.T("home.analyze"), true);

    public DashboardPage(AppState state, Action<string> navigate)
    {
        _state = state;
        _ring.Track = Ui.B("Track");
        _ring.Fill = Ui.B("Mint"); _ring.TextBrush = Ui.B("Text"); _ring.MutedBrush = Ui.B("Muted");

        var healthText = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(22, 0, 0, 0) };
        healthText.Children.Add(Ui.Text(Loc.T("home.health"), 17, "Text", true));
        _status.Margin = new Thickness(0, 6, 0, 4); healthText.Children.Add(_status);
        healthText.Children.Add(_meta);
        var btns = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
        _analyse.Click += async (_, _) => await _state.AnalyseAsync();
        btns.Children.Add(_analyse);
        _analyse.Margin = new Thickness(0, 0, 9, 6);
        var pc = Ui.Btn(Loc.T("nav.pc")); pc.Margin = new Thickness(0, 0, 0, 6); pc.Click += (_, _) => navigate("pc");
        btns.Children.Add(pc);
        healthText.Children.Add(btns);
        var ro = Ui.Text(Loc.T("home.readonly"), 11, "Muted"); ro.Margin = new Thickness(0, 10, 0, 0); healthText.Children.Add(ro);
        var health = new DockPanel();
        DockPanel.SetDock(_ring, Dock.Left); health.Children.Add(_ring); health.Children.Add(healthText);

        var hero = new Grid();
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.5, GridUnitType.Star) });
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var hc = Ui.Card(health, new Thickness(0, 0, 7, 0)); Grid.SetColumn(hc, 0); hero.Children.Add(hc);
        var ic = Ui.Card(_identity, new Thickness(7, 0, 0, 0)); Grid.SetColumn(ic, 1); hero.Children.Add(ic);

        var findingsBox = new StackPanel();
        findingsBox.Children.Add(Ui.Text(Loc.T("home.findings"), 17, "Text", true));
        _findings.Margin = new Thickness(0, 10, 0, 0); findingsBox.Children.Add(_findings);

        var root = new StackPanel();
        root.Children.Add(Ui.Header(Loc.T("home.title"), Loc.T("home.sub")));
        root.Children.Add(hero);
        _scores.Margin = new Thickness(0, 14, 0, 0); root.Children.Add(_scores);
        var live = _live.View; live.Margin = new Thickness(0, 14, 0, 0); root.Children.Add(live);
        root.Children.Add(Ui.Card(findingsBox, new Thickness(0, 14, 0, 8)));
        Content = Ui.Scroll(root);

        _onChanged = () => Dispatcher.Invoke(Render);
        _state.Changed += _onChanged;
        Render();
    }

    /// <summary>Called when the page is thrown away (theme or language change): stop listening and stop the timer.</summary>
    public void Dispose() { _state.Changed -= _onChanged; _live.Dispose(); }

    static FrameworkElement Fact(string label, string? value)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 7) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.Children.Add(Ui.Text(label, 12, "Muted"));
        var v = Ui.Text(value ?? Loc.T("unknown"), 13, value is null ? "Warn" : "Text");
        Grid.SetColumn(v, 1); g.Children.Add(v);
        return g;
    }

    static Border ScoreCard(string title, int? value, Coverage? coverage)
    {
        var sp = new StackPanel();
        sp.Children.Add(Ui.Text(Loc.Upper(title), 11, "Muted"));
        var big = Ui.Text(value?.ToString() ?? Loc.T("unknown"), value is null ? 18 : 28, Ui.ScoreBrush(value), true);
        big.Margin = new Thickness(0, 8, 0, 0);
        sp.Children.Add(big);
        if (coverage is not null) { var c = Ui.Text($"{Loc.T("home.coverage")}: {coverage}", 11, coverage.Value.Measured < coverage.Value.Total ? "Warn" : "Muted"); c.Margin = new Thickness(0, 4, 0, 0); sp.Children.Add(c); }
        return Ui.Card(sp);
    }

    void Render()
    {
        _analyse.IsEnabled = !_state.Busy;
        _analyse.Content = _state.Busy ? Loc.T("home.analyzing") : _state.LastError is not null ? Loc.T("home.retry") : Loc.T("home.analyze");
        var h = _state.Health; var s = _state.Snapshot;
        _ring.Value = h?.Overall;
        _ring.Fill = Ui.B(Ui.ScoreBrush(h?.Overall) == "Muted" ? "Mint" : Ui.ScoreBrush(h?.Overall));
        if (h is null) { _status.Text = _state.Busy ? Loc.T("home.analyzing") : Loc.T("unknown"); _status.Foreground = Ui.B("Muted"); _meta.Text = ""; }
        else
        {
            _status.Text = h.InsufficientData ? Loc.T("home.insufficient") : h.Overall is null ? Loc.T("unknown") : h.Overall >= 85 ? Loc.T("home.good") : h.Overall >= 65 ? Loc.T("home.mid") : Loc.T("home.bad");
            _status.Foreground = Ui.B(Ui.ScoreBrush(h.Overall));
            _meta.Text = $"{Loc.T("home.last")}: {_state.AnalysedAt:yyyy-MM-dd HH:mm}  ·  {Loc.T("home.coverage")}: {h.Measured} / {h.Total}" + (h.CappedByCritical ? "\n" + Loc.T("home.capped") : "");
            if (_state.Skipped.Count > 0) _meta.Text += $"\n{Loc.T("home.skipped")}: {string.Join(", ", _state.Skipped)}";
        }

        if (_state.LastError is not null && !_state.Busy) { _status.Text = _state.LastError; _status.Foreground = Ui.B("Red"); }

        _identity.Children.Clear();
        _identity.Children.Add(Ui.Text(s?.Model ?? Loc.T("nav.pc"), 17, "Text", true));
        var type = Ui.Text(s?.DeviceType ?? "", 12, "Mint"); type.Margin = new Thickness(0, 3, 0, 12); _identity.Children.Add(type);
        if (s is not null)
        {
            _identity.Children.Add(Fact(Loc.T("s.cpu"), s.Cpu));
            _identity.Children.Add(Fact(Loc.T("s.gpu"), s.Gpus.Count == 0 ? null : string.Join(" + ", s.Gpus)));
            _identity.Children.Add(Fact(Loc.T("s.ram"), Fmt.Bytes(s.RamBytes)));
            _identity.Children.Add(Fact(Loc.T("s.storage"), Fmt.Bytes(s.StorageBytes)));
            _identity.Children.Add(Fact("Windows", s.Os));
        }

        _scores.Children.Clear(); _scores.ColumnDefinitions.Clear();
        var cards = new UIElement[]
        {
            ScoreCard(Loc.T("score.security"), h?.Security, h?.SecurityCoverage), ScoreCard(Loc.T("score.performance"), h?.Performance, h?.PerformanceCoverage),
            ScoreCard(Loc.T("score.hardware"), h?.Hardware, h?.HardwareCoverage), ScoreCard(Loc.T("score.stability"), h?.Stability, h?.StabilityCoverage)
        };
        var cols = Ui.Columns(14, cards);
        _scores.Children.Add(cols);

        _findings.Children.Clear();
        if (h is null) return;
        if (h.Findings.Count == 0) _findings.Children.Add(Ui.Text(Loc.T("home.nofindings"), 13, "Mint"));
        foreach (var f in h.Findings)
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var dot = Ui.Text(f.Severity == Severity.Critical ? "!!" : f.Severity == Severity.Warning ? "!" : "i", 12, f.Severity == Severity.Critical ? "Red" : f.Severity == Severity.Warning ? "Warn" : "Blue", true);
            dot.Width = 26; DockPanel.SetDock(dot, Dock.Left);
            row.Children.Add(dot); row.Children.Add(Ui.Text(f.Text, 13));
            _findings.Children.Add(row);
        }
    }
}

internal sealed class ComputerPage : UserControl, IDisposable
{
    readonly Action _onChanged;
    public void Dispose() => _state.Changed -= _onChanged;
    readonly AppState _state;
    readonly WrapPanel _cards = new();
    readonly CheckBox _mask = new() { IsChecked = true, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
    /// <summary>The "hide private details" box hides them on screen too, not only in exports.</summary>
    bool HideOnScreen => _mask.IsChecked == true;
    readonly TextBlock _note = Ui.Text("", 12, "Muted");

    public ComputerPage(AppState state)
    {
        _state = state;
        _mask.Content = Ui.Text(Loc.T("pc.mask"), 13, "Muted");
        _mask.Checked += (_, _) => Render(); _mask.Unchecked += (_, _) => Render();
        var bar = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
        bar.Children.Add(_mask);
        foreach (var fmt in new[] { "HTML", "JSON", "CSV", "TXT" })
        {
            var b = Ui.Btn($"{Loc.T("pc.export")} {fmt}"); b.Margin = new Thickness(0, 0, 8, 0);
            b.Click += (_, _) => Export(fmt);
            bar.Children.Add(b);
        }
        var root = new StackPanel();
        root.Children.Add(Ui.Header(Loc.T("pc.title"), Loc.T("pc.sub")));
        root.Children.Add(bar);
        _note.Margin = new Thickness(0, 0, 0, 12); root.Children.Add(_note);
        root.Children.Add(_cards);
        Content = Ui.Scroll(root);
        SizeChanged += (_, _) => Layout2();
        _onChanged = () => Dispatcher.Invoke(Render);
        _state.Changed += _onChanged;
        Render();
    }

    void Layout2()
    {
        double w = Math.Max(320, (ActualWidth - 40) / (ActualWidth > 900 ? 2 : 1) - 14);
        foreach (var c in _cards.Children.OfType<FrameworkElement>()) c.Width = w;
    }

    void Render()
    {
        _cards.Children.Clear();
        var s = _state.Snapshot;
        if (s is null) { _note.Text = _state.Busy ? Loc.T("home.analyzing") : Loc.T("unknown"); return; }
        _note.Text = Loc.T("pc.admin");
        foreach (var sec in s.Sections)
        {
            var sp = new StackPanel();
            var title = Ui.Text(sec.Title, 15, "Mint", true); title.Margin = new Thickness(0, 0, 0, 10); sp.Children.Add(title);
            foreach (var it in sec.Items)
            {
                var g = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
                g.Children.Add(Ui.Text(it.Label, 13, "Muted"));
                var v = Ui.Text(HideOnScreen && it.Sensitive && it.Value is not null ? Exporter.Masked : it.Display, 13, it.Value is null ? "Warn" : "Text");
                Grid.SetColumn(v, 1); g.Children.Add(v);
                sp.Children.Add(g);
            }
            _cards.Children.Add(Ui.Card(sp, new Thickness(0, 0, 14, 14)));
        }
        Layout2();
    }

    void Export(string fmt)
    {
        var s = _state.Snapshot;
        if (s is null) return;
        bool mask = _mask.IsChecked == true;
        var ext = fmt.ToLowerInvariant();
        var path = Dialogs.SaveFile($"PC-Care-PRO-{DateTime.Now:yyyyMMdd-HHmm}.{ext}", $"{fmt} (*.{ext})|*.{ext}");
        if (path is null) return;
        try
        {
            var text = fmt switch
            {
                "HTML" => Exporter.ToHtml(s.Sections, mask),
                "JSON" => Exporter.ToJson(s.Sections, mask),
                "CSV" => Exporter.ToCsv(s.Sections, mask),
                _ => Exporter.ToText(s.Sections, mask)
            };
            File.WriteAllText(path, text, new UTF8Encoding(true));
            _note.Text = $"{Loc.T("pc.saved")}: {path}"; _note.Foreground = Ui.B("Mint");
        }
        catch (Exception ex) { _note.Text = $"{Loc.T("pc.saveFail")}: {ex.Message}"; _note.Foreground = Ui.B("Red"); }
    }
}

internal sealed class LivePage : UserControl, IDisposable
{
    readonly LiveCards _live = new(150);
    public void Dispose() => _live.Dispose();
    public LivePage()
    {
        var root = new StackPanel();
        root.Children.Add(Ui.Header(Loc.T("live.title"), Loc.T("live.sub")));
        root.Children.Add(_live.View);
        var note = Ui.Text(Loc.T("live.sensors"), 12, "Muted");
        root.Children.Add(Ui.Card(note, new Thickness(0, 14, 0, 0)));
        Content = Ui.Scroll(root);
    }
}

internal sealed class ToolsPage : UserControl
{
    readonly WrapPanel _wrap = new();
    readonly TextBlock _msg = Ui.Text("", 12, "Warn");

    public ToolsPage()
    {
        var root = new StackPanel();
        root.Children.Add(Ui.Header(Loc.T("tools.title"), Loc.T("tools.sub")));
        _msg.Margin = new Thickness(0, 0, 0, 10); root.Children.Add(_msg);
        foreach (var t in WindowsTools.All)
        {
            var sp = new DockPanel();
            var open = Ui.Btn(Loc.T("tools.open")); open.VerticalAlignment = VerticalAlignment.Center; open.Margin = new Thickness(10, 0, 0, 0);
            System.Windows.Automation.AutomationProperties.SetName(open, Loc.T("tools.open") + " " + t.Name);
            var id = t.Id;
            open.Click += (_, _) => Launch(id);
            DockPanel.SetDock(open, Dock.Right); sp.Children.Add(open);
            var txt = new StackPanel();
            txt.Children.Add(Ui.Text(t.Name, 14, "Text", true));
            var d = Ui.Text(t.Description, 12, "Muted"); d.Margin = new Thickness(0, 3, 0, 0); txt.Children.Add(d);
            sp.Children.Add(txt);
            var card = Ui.Card(sp, new Thickness(0, 0, 12, 12)); card.Padding = new Thickness(16, 13, 16, 13);
            _wrap.Children.Add(card);
        }
        root.Children.Add(_wrap);
        Content = Ui.Scroll(root);
        SizeChanged += (_, _) =>
        {
            double w = Math.Max(300, (ActualWidth - 40) / (ActualWidth > 1100 ? 3 : ActualWidth > 760 ? 2 : 1) - 12);
            foreach (var c in _wrap.Children.OfType<FrameworkElement>()) c.Width = w;
        };
    }

    void Launch(string id)
    {
        var t = WindowsTools.Find(id);   // only entries of the fixed allow-list can be started
        if (t is null) return;
        try { Dialogs.Launch(t); _msg.Text = ""; }
        catch { _msg.Text = $"{t.Name}: {Loc.T("tools.fail")}"; }
    }
}

internal sealed class AboutPage : UserControl
{
    public AboutPage()
    {
        var ver = BuildInfo.Version;
        var sp = new StackPanel();
        sp.Children.Add(Ui.Text("MahmutCandan PC Care PRO", 20, "Text", true));
        var sub = Ui.Text(Loc.T("app.sub"), 11, "Mint"); sub.Margin = new Thickness(0, 4, 0, 14); sp.Children.Add(sub);
        sp.Children.Add(Ui.Text($"{Loc.T("about.version")}: {ver}", 13, "Muted"));
        sp.Children.Add(Ui.Text($"{Loc.T("about.commit")}: {BuildInfo.Commit ?? Loc.T("unknown")}", 13, "Muted"));
        var signer = BuildInfo.Signer;
        var sig = Ui.Text(signer is null ? Loc.T("about.unsigned") : $"{Loc.T("about.signed")}: {signer}", 13, signer is null ? "Warn" : "Mint");
        sig.Margin = new Thickness(0, 6, 0, 0); sp.Children.Add(sig);
        foreach (var k in new[] { "about.text", "about.alpha", "about.planned", "about.privacy" }) { var t = Ui.Text(Loc.T(k), 14, k == "about.alpha" ? "Warn" : k == "about.planned" ? "Muted" : "Text"); t.Margin = new Thickness(0, 12, 0, 0); sp.Children.Add(t); }
        var owner = Ui.Text("MahmutCandan © 2026", 12, "Muted"); owner.Margin = new Thickness(0, 18, 0, 0); sp.Children.Add(owner);
        var root = new StackPanel();
        root.Children.Add(Ui.Header(Loc.T("about.title"), "Your Computer. Your Control."));
        root.Children.Add(Ui.Card(sp));
        Content = Ui.Scroll(root);
    }
}


/// <summary>Cards of label/value rows loaded in the background, with refresh, filter and copy.</summary>
internal sealed class SectionsPage : UserControl, ILoadable, IReportsStatus
{    const bool HideOnScreen = false;

    readonly Func<List<InfoSection>> _loader;
    readonly WrapPanel _cards = new();
    readonly TextBlock _stamp = Ui.Text("", 12, "Muted");
    readonly TextBox _filter;
    readonly Grid _filterBox;
    readonly Button _refresh = Ui.Btn(Loc.T("ui.refresh"), true);
    List<InfoSection> _data = new();
    bool _busy;
    public string StatusLine { get; private set; } = "";
    public bool Failed { get; private set; }
    public int VisibleCount { get; private set; }
    public Task Pending => _loading ?? Task.CompletedTask;

    public SectionsPage(string titleKey, string subKey, Func<List<InfoSection>> loader)
    {
        _loader = loader;
        _filterBox = Ui.FilterBox(out _filter);
        var bar = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        _refresh.Margin = new Thickness(0, 0, 8, 0); _refresh.Click += async (_, _) => await LoadAsync();
        var copy = Ui.Btn(Loc.T("ui.copy")); copy.Margin = new Thickness(0, 0, 12, 0);
        copy.Click += (_, _) => { try { Dialogs.SetClipboard(Exporter.ToText(_data, true)); _stamp.Text = Loc.T("ui.copied"); } catch (Exception ex) { _stamp.Text = ex.Message; _stamp.Foreground = Ui.B("Red"); } };
        _filter.TextChanged += (_, _) => Render();
        _stamp.VerticalAlignment = VerticalAlignment.Center;
        bar.Children.Add(_refresh); bar.Children.Add(_filterBox); bar.Children.Add(copy); bar.Children.Add(_stamp);
        var root = new StackPanel();
        root.Children.Add(Ui.Header(Loc.T(titleKey), Loc.T(subKey)));
        root.Children.Add(bar);
        root.Children.Add(_cards);
        Content = Ui.Scroll(root);
        SizeChanged += (_, _) => Fit();
        Loaded += async (_, _) => { if (_data.Count == 0) await LoadAsync(); };
    }

    Task? _loading;
    /// <summary>Starts a load, or returns the one already running so callers can wait for it.</summary>
    public Task LoadAsync() => _loading is { IsCompleted: false } ? _loading : (_loading = LoadCoreAsync());

    async Task LoadCoreAsync()
    {
        if (_busy) return;
        _busy = true; _refresh.IsEnabled = false; _stamp.Text = Loc.T("ui.scanning");
        try
        {
            _data = await Task.Run(_loader);
            Failed = false;
            int known = _data.Sum(s => s.Items.Count(i => i.IsKnown)), total = _data.Sum(s => s.Items.Count);
            StatusLine = $"sections={_data.Count} known={known}/{total}";
            _stamp.Text = $"{Loc.T("ui.lastScan")}: {DateTime.Now:HH:mm:ss}  ·  {Loc.T("home.coverage")}: {known} / {total}";
        }
        catch (Exception ex) { Failed = true; StatusLine = "ERROR " + ex.Message; _stamp.Text = ex.Message; _stamp.Foreground = Ui.B("Red"); }
        finally { _busy = false; _refresh.IsEnabled = true; }
        Render();
    }

    void Fit()
    {
        double w = Math.Max(320, (ActualWidth - 40) / (ActualWidth > 900 ? 2 : 1) - 14);
        foreach (var c in _cards.Children.OfType<FrameworkElement>()) c.Width = w;
    }

    void Render()
    {
        _cards.Children.Clear();
        var q = _filter.Text.Trim();
        foreach (var sec in _data)
        {
            var items = q.Length == 0 ? sec.Items : sec.Items.Where(i => i.Label.Contains(q, StringComparison.CurrentCultureIgnoreCase) || i.Display.Contains(q, StringComparison.CurrentCultureIgnoreCase) || sec.Title.Contains(q, StringComparison.CurrentCultureIgnoreCase)).ToList();
            if (items.Count == 0) continue;
            var sp = new StackPanel();
            var title = Ui.Text(sec.Title, 15, "Mint", true); title.Margin = new Thickness(0, 0, 0, 10); sp.Children.Add(title);
            foreach (var it in items)
            {
                var g = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
                g.Children.Add(Ui.Text(it.Label, 13, "Muted"));
                var v = Ui.Text(HideOnScreen && it.Sensitive && it.Value is not null ? Exporter.Masked : it.Display, 13, it.Value is null ? "Warn" : "Text");
                Grid.SetColumn(v, 1); g.Children.Add(v);
                sp.Children.Add(g);
            }
            _cards.Children.Add(Ui.Card(sp, new Thickness(0, 0, 14, 14)));
        }
        VisibleCount = _cards.Children.Count;
        Fit();
    }
}

/// <summary>A scanned table (drivers, programs, updates) with notes, filter and CSV export. Read-only.</summary>
internal sealed class TablePage : UserControl, ILoadable, IReportsStatus
{
    readonly Func<TableResult> _loader;
    readonly string[] _columns; readonly double[] _weights;
    readonly StackPanel _rows = new(), _notes = new();
    readonly TextBlock _stamp = Ui.Text("", 12, "Muted");
    readonly TextBox _filter;
    readonly Grid _filterBox;
    readonly Button _scan;
    TableResult? _data;
    bool _busy;
    const int MaxRows = 1500;
    public string StatusLine { get; private set; } = "";
    public bool Failed { get; private set; }
    public int VisibleCount { get; private set; }
    public Task Pending => _loading ?? Task.CompletedTask;

    readonly Action? _prepare;

    public TablePage(string titleKey, string subKey, string[] columns, double[] weights, Func<TableResult> loader, bool autoLoad, Action? prepare = null)
    {
        _prepare = prepare;
        _loader = loader; _columns = columns; _weights = weights;
        _filterBox = Ui.FilterBox(out _filter);
        _scan = Ui.Btn(Loc.T(autoLoad ? "ui.refresh" : "ui.scan"), true);
        _scan.Margin = new Thickness(0, 0, 8, 0); _scan.Click += async (_, _) => await LoadAsync();
        var csv = Ui.Btn(Loc.T("ui.exportCsv")); csv.Margin = new Thickness(0, 0, 12, 0); csv.Click += (_, _) => SaveCsv();
        _filter.TextChanged += (_, _) => Render();
        _stamp.VerticalAlignment = VerticalAlignment.Center;
        var bar = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        bar.Children.Add(_scan); bar.Children.Add(_filterBox); bar.Children.Add(csv); bar.Children.Add(_stamp);

        var top = new StackPanel();
        top.Children.Add(Ui.Header(Loc.T(titleKey), Loc.T(subKey)));
        top.Children.Add(bar);
        _notes.Margin = new Thickness(0, 0, 0, 10); top.Children.Add(_notes);
        top.Children.Add(Row(_columns.Select(c => Loc.T(c)).ToArray(), header: true, alt: false));

        var dock = new DockPanel();
        DockPanel.SetDock(top, Dock.Top); dock.Children.Add(top);
        dock.Children.Add(Ui.Scroll(_rows));
        Content = dock;
        if (!autoLoad) _stamp.Text = Loc.T("ui.notScanned");
        // The history changes while the program runs, so that page is read again whenever it is opened.
        Loaded += async (_, _) => { if (autoLoad && (_data is null || titleKey == "nav.history")) await LoadAsync(); };
    }

    Grid Row(string[] cells, bool header, bool alt)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 1) };
        if (alt) g.Background = Ui.B("RowAlt");
        for (int i = 0; i < _weights.Length; i++)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(_weights[i], GridUnitType.Star) });
            var text = i < cells.Length ? cells[i] : "";
            var t = Ui.Text(text, header ? 11 : 13, header ? "Muted" : "Text", header, wrap: false);
            t.Margin = new Thickness(8, header ? 4 : 7, 8, header ? 6 : 7);
            if (!header && text.Length > 18) t.ToolTip = text;
            Grid.SetColumn(t, i); g.Children.Add(t);
        }
        return g;
    }

    Task? _loading;
    /// <summary>Starts a load, or returns the one already running so callers can wait for it.</summary>
    public Task LoadAsync() => _loading is { IsCompleted: false } ? _loading : (_loading = LoadCoreAsync());

    async Task LoadCoreAsync()
    {
        if (_busy) return;
        _busy = true; _scan.IsEnabled = false; _stamp.Text = Loc.T("ui.scanning"); _stamp.Foreground = Ui.B("Muted");
        try
        {
            _prepare?.Invoke();   // e.g. ask for the WinGet agreement before the first scan
            _data = await Task.Run(_loader);
            Failed = _data.Status == OpStatus.Failed;
            StatusLine = $"rows={_data.Rows.Count} status={_data.Status} sources=[{string.Join("; ", _data.Sources.Select(x => x.Name + ":" + x.Status))}]";
        }
        catch (Exception ex)
        {
            Failed = true;
            _data = new TableResult { Status = OpStatus.Failed };
            _data.Notes.Add("[!!] " + ex.Message);
            StatusLine = "ERROR " + ex.Message;
        }
        finally { _busy = false; _scan.IsEnabled = true; }
        Render();
    }

    void Render()
    {
        _rows.Children.Clear(); _notes.Children.Clear();
        if (_data is null) return;
        // One line per data source with its own outcome: "found nothing" and "could not ask" look different.
        foreach (var src in _data.Sources)
        {
            var (mark, brush) = src.Status switch
            {
                OpStatus.Succeeded => ("[OK]", "Mint"), OpStatus.PartiallySucceeded => ("[?]", "Warn"),
                OpStatus.NotSupported => ("[--]", "Muted"), OpStatus.Unknown or OpStatus.Cancelled => ("[?]", "Warn"), _ => ("[!!]", "Red")
            };
            var t = Ui.Text($"{mark} {src.Name}: {Loc.T("st." + src.Status)}{(src.Message.Length > 0 ? " · " + src.Message : "")}", 12, brush);
            t.Margin = new Thickness(0, 0, 0, 4); _notes.Children.Add(t);
        }
        foreach (var n in _data.Notes)
        {
            var brush = n.StartsWith("[!!]") ? "Red" : n.StartsWith("[?]") ? "Warn" : n.StartsWith("[OK]") ? "Mint" : "Muted";
            var t = Ui.Text(n, 12, brush); t.Margin = new Thickness(0, 0, 0, 4); _notes.Children.Add(t);
        }
        var q = _filter.Text.Trim();
        var rows = q.Length == 0 ? _data.Rows : _data.Rows.Where(r => r.Any(c => c.Contains(q, StringComparison.CurrentCultureIgnoreCase))).ToList();
        int shown = 0;
        foreach (var r in rows) { if (shown >= MaxRows) break; _rows.Children.Add(Row(r, header: false, alt: shown % 2 == 1)); shown++; }
        VisibleCount = shown;
        var status = _data.Status == OpStatus.Succeeded ? "" : "  ·  " + Loc.T("st." + _data.Status);
        _stamp.Text = $"{Loc.T("ui.lastScan")}: {_data.ScannedAt:HH:mm:ss}  ·  {shown} / {_data.Rows.Count} {Loc.T("ui.rows")}{status}";
        _stamp.Foreground = Ui.B(_data.Status == OpStatus.Failed ? "Red" : _data.Status == OpStatus.Succeeded ? "Muted" : "Warn");
    }

    void SaveCsv()
    {
        if (_data is null || _data.Rows.Count == 0) { _stamp.Text = Loc.T("ui.noRows"); _stamp.Foreground = Ui.B("Warn"); return; }   // say so instead of doing nothing
        var path = Dialogs.SaveFile($"PC-Care-PRO-{DateTime.Now:yyyyMMdd-HHmm}.csv", "CSV (*.csv)|*.csv");
        if (path is null) return;
        try { File.WriteAllText(path, Exporter.TableToCsv(_columns.Select(c => Loc.T(c)), _data.Rows), new UTF8Encoding(true)); _stamp.Text = $"{Loc.T("pc.saved")}: {path}"; }
        catch (Exception ex) { _stamp.Text = $"{Loc.T("pc.saveFail")}: {ex.Message}"; _stamp.Foreground = Ui.B("Red"); }
    }
}


/// <summary>Facts about this build: version, source commit and who signed the file (if anyone).</summary>
internal static class BuildInfo
{
    public static string InformationalVersion { get; } =
        System.Reflection.Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion ?? "2.0";
    public static string Version => InformationalVersion.Split('+')[0];
    public static string? Commit => InformationalVersion.Contains('+') ? InformationalVersion.Split('+')[1] is { Length: >= 10 } c ? c[..10] : InformationalVersion.Split('+')[1] : null;

    /// <summary>Subject of the Authenticode certificate of the running EXE, or null when the file is not signed.
    /// This only reads the embedded signature; it is shown so an unsigned build can never look like a release.</summary>
    public static string? Signer { get; } = ReadSigner();

    static string? ReadSigner()
    {
        try
        {
            var path = Environment.ProcessPath;
            if (path is null) return null;
#pragma warning disable SYSLIB0057
            using var cert = System.Security.Cryptography.X509Certificates.X509Certificate.CreateFromSignedFile(path);
#pragma warning restore SYSLIB0057
            return cert.Subject;
        }
        catch { return null; }
    }
}
