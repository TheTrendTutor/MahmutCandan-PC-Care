using System.Diagnostics;
using System.Windows;
using Microsoft.Win32;
using PcCare.Core;

namespace PcCare.App;

/// <summary>Every place where the app leaves its own window (file dialog, message box, clipboard, launching a tool).
/// The UI test replaces these so that all buttons can be invoked without blocking dialogs or starting 22 tools.</summary>
internal static class Dialogs
{
    public static Func<string, string, string?> SaveFile = (name, filter) =>
    {
        var d = new SaveFileDialog { FileName = name, Filter = filter };
        return d.ShowDialog() == true ? d.FileName : null;
    };

    public static Func<string, string, bool> Confirm = (title, text) =>
        MessageBox.Show(text, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    /// <summary>Only entries of the fixed WindowsTools list reach this.</summary>
    public static Action<WinTool> Launch = t => Process.Start(new ProcessStartInfo(t.File, t.Args) { UseShellExecute = true });

    public static Action<string> SetClipboard = text => Clipboard.SetText(text);
}
