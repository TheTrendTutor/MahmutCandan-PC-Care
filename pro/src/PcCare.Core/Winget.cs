using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace PcCare.Core;

/// <summary>A package exactly as WinGet identifies it. Only validated values ever reach a command line.</summary>
public sealed record PackageRef(string Id, string Source, string? Version);

/// <summary>Builds the only WinGet commands this product may run and explains WinGet's exit codes.
/// There is no way to pass free text: every argument is validated against a strict pattern first.</summary>
public static class WingetCommand
{
    static readonly Regex IdRx = new(@"^[A-Za-z0-9][A-Za-z0-9._+\-]{1,127}$", RegexOptions.CultureInvariant);
    static readonly Regex VersionRx = new(@"^[A-Za-z0-9][A-Za-z0-9._+\-]{0,63}$", RegexOptions.CultureInvariant);
    public static readonly string[] Sources = { "winget", "msstore" };

    public static bool IsValidId(string? id) => id is not null && IdRx.IsMatch(id) && !id.Contains("..") && !id.StartsWith('-');
    public static bool IsValidSource(string? s) => s is not null && Array.IndexOf(Sources, s) >= 0;
    public static bool IsValidVersion(string? v) => v is null || VersionRx.IsMatch(v);
    public static string? Validate(PackageRef p) => !IsValidId(p.Id) ? "invalid-id" : !IsValidSource(p.Source) ? "invalid-source" : !IsValidVersion(p.Version) ? "invalid-version" : null;

    /// <summary>Arguments for updating exactly one package to exactly one version. Null when anything is invalid.
    /// Never uses --all. Scope and architecture are left to WinGet, which keeps what is installed.</summary>
    public static string[]? UpgradeArgs(PackageRef p, bool acceptPackageAgreements, bool acceptSourceAgreements)
    {
        if (Validate(p) is not null) return null;
        var a = new List<string> { "upgrade", "--id", p.Id, "--exact", "--source", p.Source };
        if (p.Version is not null) { a.Add("--version"); a.Add(p.Version); }
        a.Add("--silent"); a.Add("--disable-interactivity");
        if (acceptPackageAgreements) a.Add("--accept-package-agreements");
        if (acceptSourceAgreements) a.Add("--accept-source-agreements");
        return a.ToArray();
    }

    public static string[]? ListArgs(PackageRef p, bool acceptSourceAgreements)
    {
        if (!IsValidId(p.Id) || !IsValidSource(p.Source)) return null;
        var a = new List<string> { "list", "--id", p.Id, "--exact", "--source", p.Source, "--disable-interactivity" };
        if (acceptSourceAgreements) a.Add("--accept-source-agreements");
        return a.ToArray();
    }

    /// <summary>Finds the installed version in "winget list" output: the token after the package id.
    /// Independent of the display language because it does not read the header.</summary>
    public static string? InstalledVersionFromList(string stdout, string id)
    {
        foreach (var raw in stdout.Split('\n'))
        {
            var tk = raw.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            int i = Array.FindIndex(tk, t => string.Equals(t, id, StringComparison.OrdinalIgnoreCase));
            if (i < 1 || i + 1 >= tk.Length) continue;          // the id column is never the first one (name precedes it)
            var v = tk[i + 1];
            if (v == "<" && i + 2 < tk.Length) v = tk[i + 2];
            return v;
        }
        return null;
    }

    /// <summary>WinGet exit code to outcome. Codes from Microsoft's published return-code list.</summary>
    public static (OpState state, string? key, bool restart) MapExit(int code) => unchecked((uint)code) switch
    {
        0 => (OpState.Succeeded, null, false),
        0x8A15002B => (OpState.Failed, "wg.notApplicable", false),
        0x8A15010D => (OpState.Failed, "wg.alreadyInstalled", false),
        0x8A150109 => (OpState.RestartRequired, "wg.rebootToFinish", true),
        0x8A15010A => (OpState.RestartRequired, "wg.rebootToInstall", true),
        0x8A15010B => (OpState.RestartRequired, "wg.rebootInitiated", true),
        0x8A15010C or 0x8A150005 => (OpState.Cancelled, "wg.cancelledByUser", false),
        0x8A150101 or 0x8A150103 or 0x8A150111 => (OpState.Failed, "wg.inUse", false),
        0x8A150102 => (OpState.Failed, "wg.installInProgress", false),
        0x8A150105 => (OpState.Failed, "wg.diskFull", false),
        0x8A150106 => (OpState.Failed, "wg.memory", false),
        0x8A150107 => (OpState.Failed, "wg.noNetwork", false),
        0x8A150008 => (OpState.Failed, "wg.downloadFailed", false),
        0x8A150011 or 0x8A15002D => (OpState.Failed, "wg.hashMismatch", false),
        0x8A150041 => (OpState.Failed, "wg.packageAgreements", false),
        0x8A150046 => (OpState.Failed, "wg.sourceAgreements", false),
        0x8A150045 => (OpState.Failed, "wg.sourceUnavailable", false),
        0x8A150014 or 0x8A150017 => (OpState.Failed, "wg.notFound", false),
        0x8A150016 => (OpState.Failed, "wg.ambiguous", false),
        0x8A150010 or 0x8A150113 => (OpState.Failed, "wg.notApplicableInstaller", false),
        0x8A150068 => (OpState.Failed, "wg.pinned", false),
        0x8A15003A or 0x8A15010F or 0x8A15001B or 0x8A15001C => (OpState.Failed, "wg.policy", false),
        0x8A150056 => (OpState.Failed, "wg.prohibitsElevation", false),
        0x8A150114 => (OpState.Failed, "wg.upgradeNotSupported", false),
        0x8A150104 or 0x8A150110 => (OpState.Failed, "wg.dependency", false),
        0x8A15010E => (OpState.Failed, "wg.downgrade", false),
        _ => (OpState.Failed, "wg.failed", false)
    };

    public const int ProhibitsElevation = unchecked((int)0x8A150056);
}

/// <summary>Runs WinGet (or stands in for it in tests).</summary>
public interface IWingetRunner
{
    /// <param name="onLine">Called for each output line while the tool runs (may be null).</param>
    ToolRun Run(string[] args, int timeoutSeconds, Action<string>? onLine);
}

public sealed class ProcessWingetRunner : IWingetRunner
{
    public ToolRun Run(string[] args, int timeoutSeconds, Action<string>? onLine)
    {
        var psi = new ProcessStartInfo("winget")
        { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        foreach (var a in args) psi.ArgumentList.Add(a);   // argument list, never a shell string
        Process? p;
        try { p = Process.Start(psi); }
        catch (System.ComponentModel.Win32Exception) { return new ToolRun(false, false, -1, "", ""); }
        if (p is null) return new ToolRun(false, false, -1, "", "");
        using (p)
        {
            var sb = new StringBuilder(); var eb = new StringBuilder();
            p.OutputDataReceived += (_, e) => { if (e.Data is null) return; lock (sb) { if (sb.Length < 200_000) sb.AppendLine(e.Data); } try { onLine?.Invoke(e.Data); } catch { } };
            p.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (eb) { if (eb.Length < 50_000) eb.AppendLine(e.Data); } };
            p.BeginOutputReadLine(); p.BeginErrorReadLine();
            if (!p.WaitForExit(timeoutSeconds * 1000))
            {
                // An installer that is killed half-way can leave a program broken, so a timeout only stops waiting.
                return new ToolRun(true, true, -1, sb.ToString(), eb.ToString());
            }
            p.WaitForExit();
            return new ToolRun(true, false, p.ExitCode, sb.ToString(), eb.ToString());
        }
    }
}

/// <summary>Phase hints taken from WinGet's output without reading any translated text.</summary>
public static class WingetProgress
{
    /// <summary>A line with the download address means the download started; the next plain line after it means the installer runs.</summary>
    public static OpState? Phase(string line, OpState current)
    {
        var t = line.Trim();
        if (t.Length == 0) return null;
        if (t.Contains("https://", StringComparison.OrdinalIgnoreCase) || t.Contains("http://", StringComparison.OrdinalIgnoreCase))
            return current is OpState.Queued or OpState.Installing or OpState.Downloading ? OpState.Downloading : null;
        if (current == OpState.Downloading && !t.Any(c => c is '█' or '▒' or '%' or '\\' or '|' or '/') && t.Any(char.IsLetter)) return OpState.Installing;
        return null;
    }
}
