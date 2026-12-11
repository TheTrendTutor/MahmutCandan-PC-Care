using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using PcCare.Core;

namespace PcCare.App;

/// <summary>Dark, light and follow-Windows themes. The choice is stored per user; nothing else is persisted.</summary>
internal static class Theme
{
    public static string Mode { get; set; } = "dark";   // dark | light | system

    static readonly Dictionary<string, string> Dark = new()
    {
        ["Bg"] = "#0B1220", ["Side"] = "#0E1828", ["Panel"] = "#131F30", ["Panel2"] = "#1B2B40", ["Line"] = "#25354B", ["Text"] = "#EEF4FC",
        ["Muted"] = "#A3B4CA", ["Mint"] = "#43E4B0", ["Blue"] = "#6CA9FF", ["Warn"] = "#FFC66D", ["Red"] = "#FF6B6B", ["OnAccent"] = "#08241C",
        ["NavHover"] = "#152236", ["NavSel"] = "#173932", ["NavSelLine"] = "#25574B", ["Track"] = "#29394C", ["RowAlt"] = "#16243A"
    };
    static readonly Dictionary<string, string> Light = new()
    {
        ["Bg"] = "#EEF3F8", ["Side"] = "#FFFFFF", ["Panel"] = "#FFFFFF", ["Panel2"] = "#EAF1F8", ["Line"] = "#D6E0EA", ["Text"] = "#15273B",
        ["Muted"] = "#536B81", ["Mint"] = "#087B60", ["Blue"] = "#215C9E", ["Warn"] = "#94600D", ["Red"] = "#B12C3A", ["OnAccent"] = "#FFFFFF",
        ["NavHover"] = "#EEF3F8", ["NavSel"] = "#D8EEE5", ["NavSelLine"] = "#A9D8C7", ["Track"] = "#D6E0EA", ["RowAlt"] = "#F5F8FB"
    };

    static bool SystemUsesLight()
    {
        try { using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"); return Convert.ToInt32(k?.GetValue("AppsUseLightTheme") ?? 0) == 1; }
        catch { return false; }
    }

    public static bool IsLight => Mode == "light" || (Mode == "system" && SystemUsesLight());

    public static void Apply()
    {
        foreach (var kv in IsLight ? Light : Dark)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(kv.Value)); b.Freeze();
            Application.Current.Resources[kv.Key] = b;
        }
    }

    public static string Next() => Mode switch { "dark" => "light", "light" => "system", _ => "dark" };

    // ---- settings (theme and language only)
    static string SettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MahmutCandan PC Care PRO", "settings.json");

    public static void Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return;
            using var doc = JsonDocument.Parse(File.ReadAllText(SettingsPath));
            if (doc.RootElement.TryGetProperty("theme", out var t) && t.GetString() is ("dark" or "light" or "system")) Mode = t.GetString()!;
            if (doc.RootElement.TryGetProperty("lang", out var l) && l.GetString() is ("tr" or "en")) Loc.Lang = l.GetString()!;
        }
        catch { }
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(new { theme = Mode, lang = Loc.Lang }));
        }
        catch { }
    }
}
