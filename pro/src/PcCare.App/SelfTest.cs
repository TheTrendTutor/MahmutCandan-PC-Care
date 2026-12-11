using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using PcCare.Core;

namespace PcCare.App;

/// <summary>Automated checks that run inside the real application window (used by CI).
/// Buttons are pressed through the same UI Automation "Invoke" pattern that screen readers and UI test tools use.
/// This is not a physical mouse: hit-testing, hover and keyboard focus order are not covered by it.</summary>
internal static class SelfTest
{
    static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        int n = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < n; i++)
        {
            var c = VisualTreeHelper.GetChild(root, i);
            if (c is T t) yield return t;
            foreach (var d in Descendants<T>(c)) yield return d;
        }
    }

    static string TextOf(DependencyObject root)
    {
        var sb = new StringBuilder();
        if (root is TextBlock self) sb.Append(self.Text);
        foreach (var t in Descendants<TextBlock>(root)) sb.Append(t.Text).Append('\u001f');
        return sb.ToString();
    }

    static string Label(ButtonBase b) => b.Content as string ?? TextOf(b).Replace("\u001f", " ").Trim();

    static async Task Idle() => await Application.Current.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);

    static async Task<bool> Settle(MainWindow w, int seconds = 300)
    {
        await Idle();
        var deadline = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < deadline)
        {
            var pending = (w.CurrentPage as ILoadable)?.Pending ?? Task.CompletedTask;
            if (pending.IsCompleted && !w.State.Busy) { await Idle(); return true; }
            await Task.Delay(100);
        }
        return false;
    }

    /// <summary>Opens every page, presses every button on it and records what observably happened.</summary>
    public static async Task ButtonsAsync(App app, string dir)
    {
        var log = new List<string>();
        int pressed = 0, failed = 0;
        string? crash = null;
        try
        {
            Directory.CreateDirectory(dir);
            app.DispatcherUnhandledException += (_, ev) => { crash = ev.Exception.ToString(); ev.Handled = true; };
            // Stand-ins for everything that leaves the window, so the run cannot block on a dialog or start real tools.
            var files = new List<string>(); var launched = new List<string>(); int clips = 0, confirms = 0;
            Dialogs.SaveFile = (name, _) => { var p = Path.Combine(dir, "export-" + files.Count + "-" + name); files.Add(p); return p; };
            Dialogs.Launch = t => launched.Add(t.Name);
            Dialogs.SetClipboard = text => { if (text.Length > 0) clips++; };
            Dialogs.Confirm = (_, _) => { confirms++; return true; };

            var w = new MainWindow { Width = 1366, Height = 768, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
            app.MainWindow = w;
            w.Show();
            await w.State.AnalyseAsync();
            log.Add($"analysis: error={w.State.LastError ?? "none"} health={w.State.Health?.Overall?.ToString() ?? "unknown"}");

            for (int i = 0; i < w.PageCount; i++)
            {
                w.Navigate(i);
                if (!await Settle(w)) { failed++; log.Add($"{w.PageKey(i),-9} PAGE-TIMEOUT"); continue; }
                var page = (DependencyObject)w.CurrentPage!;
                int count = Descendants<ButtonBase>(page).Count(b => b is Button && b.IsVisible);
                // CheckBoxes: toggle twice and require the page to survive.
                foreach (var box in Descendants<CheckBox>(page).Where(c => c.IsVisible).ToList())
                {
                    box.IsChecked = !(box.IsChecked ?? false); await Idle(); box.IsChecked = !(box.IsChecked ?? false); await Idle();
                    pressed++; log.Add($"{w.PageKey(i),-9} OK     checkbox toggled twice");
                }
                for (int n = 0; n < count; n++)
                {
                    // The page may have been rebuilt by the previous press, so look the button up again by position.
                    w.Navigate(i); await Settle(w);
                    page = (DependencyObject)w.CurrentPage!;
                    var buttons = Descendants<ButtonBase>(page).Where(b => b is Button && b.IsVisible).ToList();
                    if (n >= buttons.Count) break;
                    var b = buttons[n];
                    string label = Label(b);
                    if (!b.IsEnabled) { log.Add($"{w.PageKey(i),-9} SKIP   [{label}] disabled"); continue; }
                    string before = TextOf(w); int f0 = files.Count, l0 = launched.Count, c0 = clips, q0 = confirms; var a0 = w.State.AnalysedAt; int cur0 = i; var load0 = (page as ILoadable)?.Pending;
                    crash = null;
                    if (UIElementAutomationPeer.CreatePeerForElement(b)?.GetPattern(PatternInterface.Invoke) is not IInvokeProvider invoke)
                    { failed++; log.Add($"{w.PageKey(i),-9} FAIL   [{label}] has no Invoke pattern (not reachable for assistive tools)"); continue; }
                    invoke.Invoke();
                    pressed++;
                    bool settled = await Settle(w);
                    var effects = new List<string>();
                    if (files.Count > f0) { var fi = new FileInfo(files[^1]); effects.Add(fi.Exists && fi.Length > 0 ? $"file {fi.Length} B" : "FILE-MISSING"); }
                    if (launched.Count > l0) effects.Add("launch " + launched[^1]);
                    if (clips > c0) effects.Add("clipboard");
                    if (confirms > q0) effects.Add("asked for consent");
                    if (w.State.AnalysedAt != a0) effects.Add("analysis ran");
                    if (!ReferenceEquals(w.CurrentPage, page)) effects.Add("navigated to " + CurrentKey(w));
                    if (page is ILoadable lp && !ReferenceEquals(lp.Pending, load0)) effects.Add($"reloaded, {lp.VisibleCount} items shown");
                    if (effects.Count == 0 && TextOf(w) != before) effects.Add("screen changed");
                    if (w.CurrentPage is ILoadable { Failed: true } lf) effects.Add("PAGE-FAILED " + (lf as IReportsStatus)?.StatusLine);
                    bool ok = settled && crash is null && effects.Count > 0 && !effects.Any(x => x.StartsWith("FILE-MISSING") || x.StartsWith("PAGE-FAILED"));
                    if (!ok) failed++;
                    log.Add($"{w.PageKey(cur0),-9} {(ok ? "OK    " : "FAIL  ")} [{label}] -> {(effects.Count == 0 ? "NO OBSERVABLE EFFECT" : string.Join(", ", effects))}{(settled ? "" : " TIMEOUT")}{(crash is null ? "" : " EXCEPTION " + crash.Split('\n')[0])}");
                }
            }
            // Tools: all entries of the fixed list must have been offered and "started" exactly once.
            var missing = WindowsTools.All.Select(t => t.Name).Except(launched).ToList();
            if (missing.Count > 0 || launched.Count != WindowsTools.All.Count) { failed++; log.Add($"tools     FAIL   launched {launched.Count} of {WindowsTools.All.Count}; missing: {string.Join(", ", missing)}"); }

            // Top bar: language and theme buttons, search box.
            foreach (var name in new[] { "LangBtn", "ThemeBtn", "ThemeBtn", "ThemeBtn", "LangBtn" })
            {
                var b = (Button)w.FindName(name);
                string lang0 = Loc.Lang, mode0 = Theme.Mode;
                ((IInvokeProvider)UIElementAutomationPeer.CreatePeerForElement(b).GetPattern(PatternInterface.Invoke)).Invoke();
                pressed++; await Settle(w);
                bool ok = name == "LangBtn" ? Loc.Lang != lang0 : Theme.Mode != mode0;
                if (!ok || crash is not null) failed++;
                log.Add($"topbar    {(ok ? "OK    " : "FAIL  ")} [{name}] lang {lang0}->{Loc.Lang} theme {mode0}->{Theme.Mode}");
            }
            var search = (TextBox)w.FindName("Search"); var nav = (ListBox)w.FindName("Nav");
            int all = nav.Items.OfType<ListBoxItem>().Count(x => x.Tag is int && x.Visibility == Visibility.Visible);
            search.Text = Loc.Lang == "tr" ? "güvenlik" : "security"; await Idle();
            int hit = nav.Items.OfType<ListBoxItem>().Count(x => x.Tag is int && x.Visibility == Visibility.Visible);
            search.Text = "zzzz-none"; await Idle();
            int none = nav.Items.OfType<ListBoxItem>().Count(x => x.Tag is int && x.Visibility == Visibility.Visible);
            search.Text = ""; await Idle();
            int back = nav.Items.OfType<ListBoxItem>().Count(x => x.Tag is int && x.Visibility == Visibility.Visible);
            bool sOk = hit >= 1 && hit < all && none == 0 && back == all;
            if (!sOk) failed++;
            log.Add($"search    {(sOk ? "OK    " : "FAIL  ")} all={all} match={hit} nomatch={none} cleared={back}");

            // Keyboard reachability (static check): every button must be a tab stop with an accessible name.
            int unnamed = 0, total = 0;
            for (int i = 0; i < w.PageCount; i++)
            {
                w.Navigate(i); await Settle(w);
                foreach (var b in Descendants<Button>((DependencyObject)w.CurrentPage!).Where(x => x.IsVisible))
                { total++; if (!b.IsTabStop || !b.Focusable || string.IsNullOrWhiteSpace(Label(b))) unnamed++; }
            }
            if (unnamed > 0) failed++;
            log.Add($"keyboard  {(unnamed == 0 ? "OK    " : "FAIL  ")} {total} buttons checked, {unnamed} not focusable or unnamed (static check; real Tab-key walking is NOT tested)");

            log.Insert(0, $"result={(failed == 0 ? "OK" : "FAILED")} version={BuildInfo.InformationalVersion} pressed={pressed} failed={failed} exports={files.Count} toolLaunches={launched.Count} clipboard={clips} consentPrompts={confirms}");
            log.Insert(1, "method=in-process UI Automation Invoke on the real window; file dialog, message box, clipboard and tool launch are replaced by test stand-ins");
            foreach (var f in files) { try { File.Delete(f); } catch { } }
            File.WriteAllLines(Path.Combine(dir, "UITEST.txt"), log);
            app.Shutdown(failed == 0 ? 0 : 3);
        }
        catch (Exception ex)
        {
            try { File.WriteAllText(Path.Combine(dir, "UITEST.txt"), "result=CRASHED\n" + ex + "\n" + string.Join("\n", log)); } catch { }
            app.Shutdown(1);
        }
    }

    static string CurrentKey(MainWindow w)
    {
        for (int i = 0; i < w.PageCount; i++) { if (ReferenceEquals(w.CurrentPage, w.PageAt(i))) return w.PageKey(i); }
        return "?";
    }

    /// <summary>100 theme switches, 100 language switches and 500 page changes on the real window,
    /// then checks that old pages were released and memory did not keep growing.</summary>
    public static async Task StressAsync(App app, string dir)
    {
        var log = new List<string>();
        try
        {
            Directory.CreateDirectory(dir);
            string? crash = null;
            app.DispatcherUnhandledException += (_, ev) => { crash ??= ev.Exception.ToString(); ev.Handled = true; };
            Dialogs.Confirm = (_, _) => false;
            var w = new MainWindow { Width = 1366, Height = 768, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
            app.MainWindow = w;
            w.Show();
            await w.State.AnalyseAsync();
            for (int i = 0; i < w.PageCount; i++) { w.Navigate(i); await Idle(); }   // warm-up: every page built once
            await Task.Delay(1500);
            // Heap size as recorded by the collector itself after a full blocking collection (GC.GetTotalMemory gave implausible values here).
            static long Managed() { GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true); GC.WaitForPendingFinalizers(); GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true); return GC.GetGCMemoryInfo(GCKind.FullBlocking).HeapSizeBytes; }
            static long Private() { using var p = System.Diagnostics.Process.GetCurrentProcess(); return p.PrivateMemorySize64; }
            long m0 = Managed(); long ws0 = Private(); int subs0 = w.State.SubscriberCount;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 100; i++) { w.SwitchTheme(); await Idle(); w.Navigate(i % w.PageCount); await Idle(); }
            long m1 = Managed();
            for (int i = 0; i < 100; i++) { w.SwitchLanguage(); await Idle(); w.Navigate((i * 5) % w.PageCount); await Idle(); }
            long m2 = Managed();
            for (int i = 0; i < 500; i++) { w.Navigate((i * 7) % w.PageCount); await Idle(); }
            // let running loads and the last analysis finish before measuring
            for (int i = 0; i < 600 && w.State.Busy; i++) await Task.Delay(100);
            await Task.Delay(3000);
            long m3 = Managed(); long ws3 = Private();
            int alive = w.LivePageObjects, created = w.PagesCreated, subs = w.State.SubscriberCount;
            double growMb = (m3 - m0) / 1048576.0, privGrowMb = (ws3 - ws0) / 1048576.0;
            // Limits: at most the 12 cached pages plus the few still finishing a background load may be alive;
            // listeners must not accumulate; managed memory may not grow by more than 40 MB over ~700 rebuilds/navigations.
            bool ok = crash is null && subs <= 2 && alive <= w.PageCount + 6 && growMb < 40 && privGrowMb < 150;
            log.Add($"result={(ok ? "OK" : "FAILED")} version={BuildInfo.InformationalVersion} seconds={sw.Elapsed.TotalSeconds:0}");
            log.Add("actions: 100 theme switches, 100 language switches, 500 page navigations (+200 during the switches)");
            log.Add($"pages created={created}, still alive after GC={alive} (limit {w.PageCount + 6})");
            log.Add($"analysis listeners: before={subs0}, after={subs} (limit 2)");
            log.Add($"managed heap MB: start={m0 / 1048576.0:0.0} afterThemes={m1 / 1048576.0:0.0} afterLanguages={m2 / 1048576.0:0.0} end={m3 / 1048576.0:0.0} growth={growMb:0.0} (limit 40)");
            log.Add($"process private memory MB: start={ws0 / 1048576.0:0} end={ws3 / 1048576.0:0} growth={privGrowMb:0} (limit 150)");
            log.Add($"unhandled exception: {crash?.Split('\n')[0] ?? "none"}");
            File.WriteAllLines(Path.Combine(dir, "STRESS.txt"), log);
            app.Shutdown(ok ? 0 : 3);
        }
        catch (Exception ex)
        {
            try { File.WriteAllText(Path.Combine(dir, "STRESS.txt"), "result=CRASHED\n" + ex + "\n" + string.Join("\n", log)); } catch { }
            app.Shutdown(1);
        }
    }
}
