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
        Theme.Load();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--lang") Loc.Lang = args[i + 1] == "tr" ? "tr" : "en";
            if (args[i] == "--theme" && args[i + 1] is ("dark" or "light" or "system")) Theme.Mode = args[i + 1];
        }
        Theme.Apply();
        int shot = Array.IndexOf(args, "--screenshot");
        if (shot >= 0 && shot + 1 < args.Length) { await ScreenshotsAsync(args[shot + 1], args.Contains("--quick")); return; }
        var w = new MainWindow();
        MainWindow = w;
        w.Show();
        _ = w.State.AnalyseAsync();
    }

    /// <summary>Test mode used by CI: opens every page, waits for its real data and renders it to a PNG.</summary>
    async Task ScreenshotsAsync(string dir, bool quick)
    {
        var log = new List<string>();
        try
        {
            Directory.CreateDirectory(dir);
            DispatcherUnhandledException += (_, ev) => { File.WriteAllText(Path.Combine(dir, "error.txt"), ev.Exception.ToString()); ev.Handled = true; Shutdown(2); };
            var w = new MainWindow { Width = 1366, Height = 768, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
            MainWindow = w;
            w.Show();
            await w.State.AnalyseAsync();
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
                    state = await Task.WhenAny(load, Task.Delay(240000)) == load ? "loaded" : "TIMEOUT";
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
            log.Insert(0, $"pages={w.PageCount} lang={Loc.Lang} theme={(Theme.IsLight ? "light" : "dark")} health={w.State.Health?.Overall?.ToString() ?? "unknown"} coverage={w.State.Health?.Measured}/{w.State.Health?.Total}");
            File.WriteAllLines(Path.Combine(dir, $"ok-{tag}.txt"), log);
            Shutdown(0);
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
