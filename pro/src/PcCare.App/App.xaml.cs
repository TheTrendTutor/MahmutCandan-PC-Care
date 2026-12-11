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
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "--lang") Loc.Lang = args[i + 1] == "tr" ? "tr" : "en";
        int shot = Array.IndexOf(args, "--screenshot");
        if (shot >= 0 && shot + 1 < args.Length) { await ScreenshotsAsync(args[shot + 1]); return; }
        var w = new MainWindow();
        MainWindow = w;
        w.Show();
        _ = w.State.AnalyseAsync();
    }

    /// <summary>Test mode used by CI: renders every page to a PNG so the real UI can be reviewed without a screen.</summary>
    async Task ScreenshotsAsync(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            DispatcherUnhandledException += (_, ev) => { File.WriteAllText(Path.Combine(dir, "error.txt"), ev.Exception.ToString()); ev.Handled = true; Shutdown(2); };
            var w = new MainWindow { Width = 1366, Height = 768, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
            MainWindow = w;
            w.Show();
            await w.State.AnalyseAsync();
            for (int i = 0; i < w.PageCount; i++)
            {
                w.Navigate(i);
                await Task.Delay(i <= 2 ? 4500 : 800);   // let the live charts collect a few samples
                w.UpdateLayout();
                var root = (FrameworkElement)w.Content;
                var bmp = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                bmp.Render(root);
                var enc = new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(bmp));
                using var fs = File.Create(Path.Combine(dir, $"{i + 1}-{w.PageKey(i)}-{Loc.Lang}.png"));
                enc.Save(fs);
            }
            File.WriteAllText(Path.Combine(dir, $"ok-{Loc.Lang}.txt"), $"pages={w.PageCount} lang={Loc.Lang} health={w.State.Health?.Overall?.ToString() ?? "unknown"} coverage={w.State.Health?.Measured}/{w.State.Health?.Total}");
            Shutdown(0);
        }
        catch (Exception ex)
        {
            try { File.WriteAllText(Path.Combine(dir, "error.txt"), ex.ToString()); } catch { }
            Shutdown(1);
        }
    }
}
