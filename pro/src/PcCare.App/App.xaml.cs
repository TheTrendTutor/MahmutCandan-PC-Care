using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PcCare.Core;

namespace PcCare.App;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var args = e.Args;
        // Helper modes: no window, no settings, exit code only.
        if (args.Length >= 3 && args[0] == "--broker")
        {
            Environment.Exit(BrokerWorker.Run(args[1], args[2], BuildInfo.InformationalVersion, Environment.ProcessPath ?? ""));
            return;
        }
        if (args.Length >= 3 && args[0] == "--worker" && args[1] == "analysis")
        {
            string? W(string name) { int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            Loc.Lang = W("--lang") == "tr" ? "tr" : "en";
            var skip = (W("--skip") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
            Environment.Exit(AnalysisWorker.RunChild(args[2], skip, W("--test-hang")));
            return;
        }
        string? Arg(string name) { int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        bool testMode = args.Any(a => a is "--screenshot" or "--uitest" or "--stress" or "--optest" or "--brokertest" or "--isotest" or "--soak");
        if (testMode) Theme.Persist = false;   // automated runs never read or change a user's settings
        else Theme.Load();
        if (Arg("--lang") is string lang) Loc.Lang = lang == "tr" ? "tr" : "en";
        if (Arg("--theme") is "dark" or "light" or "system") Theme.Mode = Arg("--theme")!;
        Theme.Apply();
        if (Arg("--screenshot") is string shotDir) { await ScreenshotsAsync(shotDir, args.Contains("--quick")); return; }
        if (Arg("--uitest") is string uiDir) { await SelfTest.ButtonsAsync(this, uiDir); return; }
        if (Arg("--stress") is string stressDir) { await SelfTest.StressAsync(this, stressDir); return; }
        if (Arg("--soak") is string soakDir) { await SelfTest.SoakAsync(this, soakDir, double.TryParse(Arg("--minutes"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var m) ? m : 30); return; }
        if (Arg("--optest") is string opDir) { await SystemTests.OperationAsync(this, opDir, Arg("--package") ?? "", args.Contains("--via-broker")); return; }
        if (Arg("--brokertest") is string brDir) { await SystemTests.BrokerAsync(this, brDir); return; }
        if (Arg("--isotest") is string isoDir) { await SystemTests.IsolationAsync(this, isoDir); return; }
        var w = new MainWindow();
        MainWindow = w;
        w.Show();
        _ = w.State.AnalyseAsync();
        // If the program was closed in the middle of an operation last time: mark it and check the real state. Nothing is re-run.
        _ = Task.Run(Services.RecoverInterrupted);
    }

    /// <summary>Test mode used by CI: opens every page, waits for its real data and renders it to a PNG.
    /// Exit code: 0 = every page loaded, 3 = a page timed out or failed, 1/2 = the run itself crashed.</summary>
    async Task ScreenshotsAsync(string dir, bool quick)
    {
        var log = new List<string>();
        int bad = 0;
        try
        {
            Directory.CreateDirectory(dir);
            DispatcherUnhandledException += (_, ev) => { File.WriteAllText(Path.Combine(dir, "error.txt"), ev.Exception.ToString()); ev.Handled = true; Shutdown(2); };
            Dialogs.Confirm = (_, _) => true;   // CI machine: the WinGet agreement is accepted for the test, and logged below
            Services.HistoryPath = Path.Combine(dir, "history-screenshots.jsonl");
            var w = new MainWindow { Width = 1366, Height = 768, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
            MainWindow = w;
            w.Show();
            await w.State.AnalyseAsync();
            if (w.State.LastError is not null) { bad++; log.Add("ANALYSIS-ERROR " + w.State.LastError); }
            string tag = $"{Loc.Lang}-{(Theme.IsLight ? "light" : "dark")}";
            for (int i = 0; i < w.PageCount; i++)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                w.Navigate(i);
                await Task.Delay(300);
                string state = "shown";
                if (w.CurrentPage is ILoadable l && !quick)
                {
                    var load = l.LoadAsync();
                    state = await Task.WhenAny(load, Task.Delay(240000)) == load ? (l.Failed ? "FAILED" : "loaded") : "TIMEOUT";
                    if (state != "loaded") bad++;
                }
                await Task.Delay(w.PageKey(i) is "home" or "live" ? 4500 : 600);   // let the live charts collect samples
                w.UpdateLayout();
                var root = (FrameworkElement)w.Content;
                var bmp = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                bmp.Render(root);
                var enc = new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(bmp));
                using (var fs = File.Create(Path.Combine(dir, $"{i + 1:00}-{w.PageKey(i)}-{tag}.png"))) enc.Save(fs);
                log.Add($"{w.PageKey(i),-10} {state,-8} {sw.Elapsed.TotalSeconds,6:0.0}s  {(w.CurrentPage as IReportsStatus)?.StatusLine}");
            }
            log.Insert(0, $"result={(bad == 0 ? "OK" : "FAILED")} bad={bad} version={BuildInfo.InformationalVersion} pages={w.PageCount} lang={Loc.Lang} theme={(Theme.IsLight ? "light" : "dark")} health={w.State.Health?.Overall?.ToString() ?? "unknown"} coverage={w.State.Health?.Measured}/{w.State.Health?.Total}");
            // The file is named after the outcome, so a failed run can never leave an "ok" file behind.
            File.WriteAllLines(Path.Combine(dir, $"{(bad == 0 ? "ok" : "FAILED")}-{tag}.txt"), log);
            Shutdown(bad == 0 ? 0 : 3);
        }
        catch (Exception ex)
        {
            try { File.WriteAllText(Path.Combine(dir, "error.txt"), ex + "\n" + string.Join("\n", log)); } catch { }
            Shutdown(1);
        }
    }
}

/// <summary>Pages that can describe their last scan in one line (for the test log).</summary>
public interface IReportsStatus { string StatusLine { get; } }
