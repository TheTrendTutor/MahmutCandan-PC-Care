using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PcCare.Core;

namespace PcCare.App;

/// <summary>Update centre: lists what Windows Update and WinGet offer and really updates the selected WinGet packages
/// through the operation engine (plan, consent, install, verify, record).</summary>
internal sealed class UpdatePage : UserControl, ILoadable, IReportsStatus, IDisposable
{
    readonly Action<string> _navigate;
    readonly Action _askSourceAgreement;
    readonly StackPanel _rows = new(), _notes = new();
    readonly TextBlock _stamp = Ui.Text("", 12, "Muted"), _msg = Ui.Text("", 13, "Muted");
    readonly TextBlock _total = Ui.Text("—", 24, "Text", true), _selCount = Ui.Text("0", 24, "Text", true), _last = Ui.Text("—", 16, "Text", true), _scanState = Ui.Text("—", 16, "Text", true);
    readonly Button _scan, _run, _retry, _cancel;
    readonly TextBox _filter; readonly Grid _filterBox;
    readonly HashSet<string> _selected = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, Operation> _ops = new(StringComparer.OrdinalIgnoreCase);
    readonly Action<Operation> _onOp;
    static readonly double[] Weights = { 0.32, 2.6, 1.0, 1.0, 1.1, 1.9, 0.95, 0.95 };
    TableResult? _data; List<UpdateCandidate> _candidates = new();
    Task? _loading, _running; CancellationTokenSource? _cts; bool _busyScan, _isRunning;

    public string StatusLine { get; private set; } = "";
    public bool Failed { get; private set; }
    public int VisibleCount { get; private set; }
    public Task Pending => _running is { IsCompleted: false } ? _running : _loading ?? Task.CompletedTask;

    static string Key(UpdateCandidate c) => c.Source + "|" + c.Id;

    public UpdatePage(Action<string> navigate, Action askSourceAgreement)
    {
        _navigate = navigate; _askSourceAgreement = askSourceAgreement;
        _filterBox = Ui.FilterBox(out _filter);
        _filter.TextChanged += (_, _) => Render();
        _scan = Ui.Btn(Loc.T("ui.scan"), true); _scan.Click += async (_, _) => await LoadAsync();
        var all = Ui.Btn(Loc.T("uc.selectAll")); all.Click += (_, _) => { foreach (var c in _candidates.Where(Eligible)) _selected.Add(Key(c)); Render(); };
        _run = Ui.Btn(Loc.T("uc.updateSelected"), true); _run.Click += (_, _) => Start(_candidates.Where(c => _selected.Contains(Key(c))).ToList(), Loc.T("uc.nothingSelected"));
        var clear = Ui.Btn(Loc.T("uc.clear")); clear.Click += (_, _) => { _selected.Clear(); Render(); Say(Loc.T("uc.selected") + ": 0", "Muted"); };
        _retry = Ui.Btn(Loc.T("uc.retryFailed")); _retry.Click += (_, _) => Start(_candidates.Where(c => _ops.TryGetValue(Key(c), out var o) && o.State is OpState.Failed or OpState.Unknown or OpState.Cancelled).ToList(), Loc.T("uc.nothingToRetry"));
        _cancel = Ui.Btn(Loc.T("uc.cancel")); _cancel.Click += (_, _) => { if (_isRunning) { _cts?.Cancel(); Say(Loc.T("uc.cancelRequested"), "Warn"); } else Say(Loc.T("uc.nothingRunning") + " " + DateTime.Now.ToString("HH:mm:ss"), "Muted"); };
        var hist = Ui.Btn(Loc.T("uc.history")); hist.Click += (_, _) => _navigate("history");
        var csv = Ui.Btn(Loc.T("ui.exportCsv")); csv.Click += (_, _) => SaveCsv();

        var bar = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        foreach (var b in new UIElement[] { _scan, all, _run, clear, _retry, _cancel, hist, _filterBox, csv })
        { if (b is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 8, 8); if (b is Button bb) bb.Padding = new Thickness(13, 8, 13, 8); bar.Children.Add(b); }

        static Border Stat(string title, TextBlock value)
        {
            var sp = new StackPanel(); sp.Children.Add(Ui.Text(Loc.Upper(title), 11, "Muted")); value.Margin = new Thickness(0, 6, 0, 0); sp.Children.Add(value);
            var card = Ui.Card(sp); card.Padding = new Thickness(16, 10, 16, 10); return card;
        }
        var stats = Ui.Columns(12, Stat(Loc.T("uc.total"), _total), Stat(Loc.T("uc.selected"), _selCount), Stat(Loc.T("uc.lastScan"), _last), Stat(Loc.T("uc.scanState"), _scanState));
        stats.Margin = new Thickness(0, 0, 0, 12);

        var top = new StackPanel();
        top.Children.Add(Ui.Header(Loc.T("nav.updates"), Loc.T("sub.updates")));
        top.Children.Add(stats);
        top.Children.Add(bar);
        var line = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        _stamp.Margin = new Thickness(0, 0, 14, 0); line.Children.Add(_stamp); line.Children.Add(_msg);
        top.Children.Add(line);
        _notes.Margin = new Thickness(0, 0, 0, 8); top.Children.Add(_notes);
        top.Children.Add(Row(null, new[] { "", Loc.T("c.update"), Loc.T("c.current"), Loc.T("c.candidate"), Loc.T("c.source"), Loc.T("uc.status"), "", "" }, header: true, alt: false));

        var dock = new DockPanel();
        DockPanel.SetDock(top, Dock.Top); dock.Children.Add(top);
        dock.Children.Add(Ui.Scroll(_rows));
        Content = dock;
        _stamp.Text = Loc.T("ui.notScanned"); _scanState.Text = Loc.T("uc.notScanned");

        _onOp = op => Dispatcher.BeginInvoke(() => { _ops[op.Source + "|" + op.Target] = op; Render(); });
        Services.Engine.Changed += _onOp;
    }

    public void Dispose() { Services.Engine.Changed -= _onOp; }

    void Say(string text, string brush) { _msg.Text = text; _msg.Foreground = Ui.B(brush); }

    /// <summary>Selected automatically only when the installed version is known and the package is not excluded.</summary>
    bool Eligible(UpdateCandidate c) => !Theme.Excluded.Contains(Key(c)) && c.Current.Length > 0 && !c.Current.Equals("Unknown", StringComparison.OrdinalIgnoreCase) && !c.Current.StartsWith('<');

    public Task LoadAsync() => _loading is { IsCompleted: false } ? _loading : (_loading = LoadCoreAsync());

    async Task LoadCoreAsync()
    {
        if (_busyScan) return;
        _busyScan = true; _scan.IsEnabled = false; _stamp.Text = Loc.T("ui.scanning"); _stamp.Foreground = Ui.B("Muted");
        try
        {
            _askSourceAgreement();
            bool accept = Theme.WingetConsent == true;
            _data = await Task.Run(() => UpdateScanner.Scan(accept));
            Failed = _data.Status == OpStatus.Failed;
            _candidates = new();
            for (int i = 0; i < _data.Rows.Count; i++)
            {
                var id = _data.RowIds[i].Split('|');
                if (id.Length == 3 && id[0] == "winget") { var r = _data.Rows[i]; _candidates.Add(new UpdateCandidate(r[0], id[2], id[1], r[2], r[3])); }
            }
            _selected.RemoveWhere(k => !_candidates.Any(c => Key(c) == k));
            StatusLine = $"rows={_data.Rows.Count} updatable={_candidates.Count} status={_data.Status} sources=[{string.Join("; ", _data.Sources.Select(x => x.Name + ":" + x.Status))}]";
        }
        catch (Exception ex)
        {
            Failed = true; _data = new TableResult { Status = OpStatus.Failed }; _data.Notes.Add("[!!] " + ex.Message); StatusLine = "ERROR " + ex.Message;
        }
        finally { _busyScan = false; _scan.IsEnabled = true; }
        Render();
    }

    /// <summary>Plan, show it, ask, and only then run. Nothing is executed or recorded before the user agrees.</summary>
    void Start(List<UpdateCandidate> chosen, string emptyMessage)
    {
        if (_isRunning || Services.Engine.Busy) { Say(Loc.T("uc.busy"), "Warn"); return; }
        chosen = chosen.Where(c => !Theme.Excluded.Contains(Key(c))).ToList();
        if (chosen.Count == 0) { Say(emptyMessage + " " + DateTime.Now.ToString("HH:mm:ss"), "Muted"); return; }
        var opt = new RunOptions { UseBroker = Services.UseBroker, AcceptSourceAgreements = Theme.WingetConsent == true };
        var (plan, refused) = Services.Engine.Plan(chosen, opt);
        foreach (var op in plan) if (_ops.TryGetValue(op.Source + "|" + op.Target, out var old) && old.State is OpState.Failed or OpState.Unknown or OpState.Cancelled) op.RetryOf = old.Id;
        if (plan.Count == 0) { Say($"{refused.Count} {Loc.T("uc.refused")}", "Red"); return; }

        var sb = new StringBuilder();
        sb.AppendLine(Loc.T("uc.planHead")).AppendLine();
        foreach (var op in plan.Take(25)) sb.AppendLine($"• {op.TargetName}   {op.PreviousState} → {op.DesiredState ?? "?"}   ({op.Source})");
        if (plan.Count > 25) sb.AppendLine($"… +{plan.Count - 25}");
        if (refused.Count > 0) sb.AppendLine().AppendLine($"{refused.Count} {Loc.T("uc.refused")}: {string.Join(", ", refused.Take(5).Select(r => r.candidate.Name))}");
        sb.AppendLine().AppendLine(Loc.T("uc.planNotes"));
        if (opt.UseBroker) sb.AppendLine(Loc.T("uc.planElevated"));
        sb.AppendLine().Append(Loc.T("uc.planConfirm"));
        if (!Dialogs.Confirm(Loc.T("uc.planTitle"), sb.ToString())) { Say(Loc.T("st.Cancelled") + " " + DateTime.Now.ToString("HH:mm:ss"), "Muted"); return; }
        opt.AcceptPackageAgreements = Dialogs.Confirm(Loc.T("uc.agreeTitle"), Loc.T("uc.agreeText"));
        foreach (var op in plan) { op.ConsentGiven = true; op.AgreementsAccepted = opt.AcceptPackageAgreements; _ops[op.Source + "|" + op.Target] = op; }

        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        Say($"{Loc.T("uc.running")}: {plan.Count}", "Blue");
        _isRunning = true;
        _running = RunAsync(plan, opt, token);
        Render();
    }

    async Task RunAsync(List<Operation> plan, RunOptions opt, CancellationToken token)
    {
        try { await Task.Run(() => Services.Engine.Run(plan, opt, token)); }
        catch (Exception ex) { Say(ex.Message, "Red"); }
        finally { _isRunning = false; }   // before the final drawing, so the buttons come back
        int ok = plan.Count(o => o.State == OpState.Succeeded), bad = plan.Count(o => o.State is OpState.Failed or OpState.Unknown), other = plan.Count - ok - bad;
        Say($"{Loc.T("uc.summary")}: {ok} {Loc.T("os.Succeeded")}, {bad} {Loc.T("os.Failed")}" + (other > 0 ? $", {other} {Loc.T("ui.other")}" : ""), bad > 0 ? "Warn" : "Mint");
        foreach (var o in plan.Where(o => o.State == OpState.Succeeded)) _selected.Remove(o.Source + "|" + o.Target);
        Render();
        if (Services.RescanAfterRun) await LoadAsync();   // show what is really still outdated
    }

    Grid Row(UpdateCandidate? c, string[] cells, bool header, bool alt, string? rowId = null)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 1) };
        if (alt) g.Background = Ui.B("RowAlt");
        for (int i = 0; i < Weights.Length; i++) g.ColumnDefinitions.Add(new ColumnDefinition { Width = i == 0 ? new GridLength(34) : i >= 6 ? new GridLength(112) : new GridLength(Weights[i], GridUnitType.Star) });
        void Cell(int col, UIElement e) { Grid.SetColumn(e, col); g.Children.Add(e); }
        TextBlock T(string text, string brush = "Text") { var t = Ui.Text(text, header ? 11 : 13, header ? "Muted" : brush, header, wrap: false); t.Margin = new Thickness(8, header ? 4 : 8, 8, header ? 6 : 8); t.VerticalAlignment = VerticalAlignment.Center; if (!header && text.Length > 16) t.ToolTip = text; return t; }
        for (int i = 1; i <= 4; i++) Cell(i, T(cells[i]));
        if (header) { Cell(5, T(cells[5])); return g; }
        if (c is null) { Cell(5, T(Loc.T("uc.wuOnly"), "Muted")); return g; }

        var key = Key(c);
        bool excluded = Theme.Excluded.Contains(key);
        _ops.TryGetValue(key, out var op);
        bool active = op is not null && !op.IsTerminal && op.State != OpState.Planned;
        bool running = _isRunning;

        var box = new CheckBox { IsChecked = _selected.Contains(key), IsEnabled = !excluded && !running, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        AutomationProperties.SetName(box, c.Name);
        box.Checked += (_, _) => { _selected.Add(key); _selCount.Text = _selected.Count.ToString(); };
        box.Unchecked += (_, _) => { _selected.Remove(key); _selCount.Text = _selected.Count.ToString(); };
        Cell(0, box);

        string status; string brush = "Muted";
        if (excluded) status = Loc.T("uc.excluded");
        else if (op is not null && op.State != OpState.Planned)
        {
            status = Loc.T("os." + op.State);
            var why = op.IsTerminal ? HistoryView.Explain(op) : "";
            if (why.Length > 0) status += " · " + why;
            brush = op.State switch { OpState.Succeeded => "Mint", OpState.Failed or OpState.RollbackRequired => "Red", OpState.PartiallySucceeded or OpState.Unknown or OpState.RestartRequired or OpState.Cancelled => "Warn", _ => "Blue" };
        }
        else status = Eligible(c) ? "" : Loc.T("uc.unknownVersion");
        if (active)
        {
            // Real progress is not available from WinGet, so an indeterminate bar is shown instead of an invented percentage.
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) };
            var st = Ui.Text(status, 12, "Blue", false, false);
            sp.Children.Add(st);
            sp.Children.Add(new ProgressBar { IsIndeterminate = true, Height = 4, Margin = new Thickness(0, 4, 0, 0), Foreground = Ui.B("Mint"), Background = Ui.B("Track"), BorderThickness = new Thickness(0) });
            Cell(5, sp);
        }
        else Cell(5, T(status, brush));

        var upd = Ui.Btn(Loc.T("uc.update")); upd.Padding = new Thickness(10, 5, 10, 5); upd.Margin = new Thickness(0, 3, 6, 3); upd.IsEnabled = !excluded && !running;
        AutomationProperties.SetName(upd, Loc.T("uc.update") + ": " + c.Name);
        upd.Click += (_, _) => Start(new List<UpdateCandidate> { c }, Loc.T("uc.nothingSelected"));
        Cell(6, upd);
        var exc = Ui.Btn(Loc.T(excluded ? "uc.include" : "uc.exclude")); exc.Padding = new Thickness(10, 5, 10, 5); exc.Margin = new Thickness(0, 3, 6, 3); exc.IsEnabled = !running;
        AutomationProperties.SetName(exc, Loc.T(excluded ? "uc.include" : "uc.exclude") + ": " + c.Name);
        exc.Click += (_, _) =>
        {
            if (!Theme.Excluded.Remove(key)) { Theme.Excluded.Add(key); _selected.Remove(key); }
            var err = Theme.Save();
            if (err is not null) Say($"{Loc.T("ui.settingsFail")}: {err}", "Red");
            Render();
        };
        Cell(7, exc);
        return g;
    }

    void Render()
    {
        _rows.Children.Clear(); _notes.Children.Clear();
        _selCount.Text = _selected.Count.ToString();
        bool running = _isRunning;
        _run.IsEnabled = !running; _retry.IsEnabled = !running; _scan.IsEnabled = !running && !_busyScan;
        if (_data is null) return;
        foreach (var src in _data.Sources)
        {
            var (mark, brush) = src.Status switch
            {
                OpStatus.Succeeded => ("[OK]", "Mint"), OpStatus.PartiallySucceeded => ("[?]", "Warn"),
                OpStatus.NotSupported => ("[--]", "Muted"), OpStatus.Unknown or OpStatus.Cancelled => ("[?]", "Warn"), _ => ("[!!]", "Red")
            };
            var t = Ui.Text($"{mark} {src.Name}: {Loc.T("st." + src.Status)}{(src.Message.Length > 0 ? " · " + src.Message : "")}", 12, brush);
            t.Margin = new Thickness(0, 0, 0, 3); _notes.Children.Add(t);
        }
        foreach (var n in _data.Notes.Where(n => n.StartsWith("[")))
        {
            var t = Ui.Text(n, 12, n.StartsWith("[!!]") ? "Red" : n.StartsWith("[?]") ? "Warn" : "Mint"); t.Margin = new Thickness(0, 0, 0, 3); _notes.Children.Add(t);
        }
        var q = _filter.Text.Trim();
        int shown = 0;
        for (int i = 0; i < _data.Rows.Count; i++)
        {
            var r = _data.Rows[i];
            if (q.Length > 0 && !r.Any(x => x.Contains(q, StringComparison.CurrentCultureIgnoreCase))) continue;
            var id = _data.RowIds[i].Split('|');
            var cand = id.Length == 3 && id[0] == "winget" ? _candidates.FirstOrDefault(c => c.Id == id[2] && c.Source == id[1]) : null;
            _rows.Children.Add(Row(cand, new[] { "", r[0], r[2], r[3], r[4] }, header: false, alt: shown % 2 == 1));
            shown++;
        }
        VisibleCount = shown;
        _total.Text = _candidates.Count(c => !Theme.Excluded.Contains(Key(c))).ToString();
        _last.Text = _data.ScannedAt.ToString("HH:mm:ss");
        _scanState.Text = Loc.T("st." + _data.Status);
        _scanState.Foreground = Ui.B(_data.Status == OpStatus.Succeeded ? "Mint" : _data.Status == OpStatus.Failed ? "Red" : "Warn");
        _stamp.Text = $"{shown} / {_data.Rows.Count} {Loc.T("ui.rows")}";
    }

    void SaveCsv()
    {
        if (_data is null || _data.Rows.Count == 0) { Say(Loc.T("ui.notScanned"), "Muted"); return; }
        var path = Dialogs.SaveFile($"PC-Care-PRO-{DateTime.Now:yyyyMMdd-HHmm}.csv", "CSV (*.csv)|*.csv");
        if (path is null) return;
        try { File.WriteAllText(path, Exporter.TableToCsv(UpdateScanner.Columns.Select(c => Loc.T(c)), _data.Rows), new UTF8Encoding(true)); Say($"{Loc.T("pc.saved")}: {path}", "Mint"); }
        catch (Exception ex) { Say($"{Loc.T("pc.saveFail")}: {ex.Message}", "Red"); }
    }
}
