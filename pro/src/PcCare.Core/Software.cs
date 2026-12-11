using System.Diagnostics;
using System.Text;
using Microsoft.Win32;

namespace PcCare.Core;

/// <summary>Installed programs, read from the uninstall registry keys (read-only).</summary>
public static class InstalledPrograms
{
    public static readonly string[] Columns = { "c.program", "c.version", "c.publisher", "c.installed", "c.size", "c.scope" };

    public static TableResult Scan()
    {
        var res = new TableResult();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Read(RegistryKey root, string path, string scope)
        {
            try
            {
                using var key = root.OpenSubKey(path);
                if (key is null) return;
                foreach (var sub in key.GetSubKeyNames())
                {
                    try
                    {
                        using var k = key.OpenSubKey(sub);
                        if (k is null) continue;
                        var name = Convert.ToString(k.GetValue("DisplayName"))?.Trim();
                        if (string.IsNullOrEmpty(name)) continue;
                        if (Convert.ToInt32(k.GetValue("SystemComponent") ?? 0) == 1) continue;
                        if (k.GetValue("ParentKeyName") is not null) continue;   // patches and sub-components
                        var ver = Convert.ToString(k.GetValue("DisplayVersion")) ?? "";
                        if (!seen.Add(name + "|" + ver)) continue;
                        var date = Convert.ToString(k.GetValue("InstallDate")) ?? "";
                        if (date.Length == 8 && date.All(char.IsDigit)) date = $"{date[..4]}-{date.Substring(4, 2)}-{date.Substring(6, 2)}"; else date = "";
                        var sizeKb = k.GetValue("EstimatedSize");
                        var size = sizeKb is null ? "" : Fmt.Bytes(Convert.ToUInt64(sizeKb) * 1024) ?? "";
                        res.Rows.Add(new[] { name, ver, Convert.ToString(k.GetValue("Publisher")) ?? "", date, size, scope });
                    }
                    catch { }
                }
            }
            catch { }
        }
        const string u = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        Read(Registry.LocalMachine, u, Loc.T("scope.machine"));
        Read(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall", Loc.T("scope.machine"));
        Read(Registry.CurrentUser, u, Loc.T("scope.user"));
        res.Rows.Sort((a, b) => string.Compare(a[0], b[0], StringComparison.CurrentCultureIgnoreCase));
        res.Notes.Add(Loc.T("sw.note"));
        return res;
    }
}

public sealed record WingetPackage(string Name, string Id, string Current, string Available, string Source);

/// <summary>Parser for "winget upgrade" output (ported from PC Care 1.6, same test cases).</summary>
public static class WingetParser
{
    /// <summary>Rows are read from the right (id, version, available, source), so localized headers do not matter.
    /// Rows whose id is truncated or unreadable are counted as skipped, never guessed.</summary>
    public static (List<WingetPackage> packages, int skipped) Parse(IEnumerable<string> lines)
    {
        var list = new List<WingetPackage>(); int skipped = 0;
        var all = lines.ToList();
        int start = 0;
        for (int i = 0; i < all.Count; i++) if (System.Text.RegularExpressions.Regex.IsMatch(all[i], @"^-{10,}\s*$")) { start = i + 1; break; }
        for (int j = start; j < all.Count; j++)
        {
            var ln = all[j].TrimEnd();
            if (!System.Text.RegularExpressions.Regex.IsMatch(ln, @"\s(winget|msstore)$")) continue;
            var tk = ln.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (tk.Length < 5) continue;
            int n = tk.Length; string available = tk[n - 2], current = tk[n - 3]; int idIx = n - 4;
            if (tk[idIx] == "<" && idIx >= 2) { current = "< " + current; idIx--; }
            var id = tk[idIx];
            bool ok = System.Text.RegularExpressions.Regex.IsMatch(id, @"^[A-Za-z0-9][A-Za-z0-9_+\-]*(\.[A-Za-z0-9_+\-]+)+$") || System.Text.RegularExpressions.Regex.IsMatch(id, @"^[A-Z0-9]{12}$");
            if (!ok || idIx < 1) { skipped++; continue; }
            list.Add(new WingetPackage(string.Join(" ", tk.Take(idIx)), id, current, available, tk[n - 1]));
        }
        return (list, skipped);
    }
}

/// <summary>Read-only update scan. It lists what is available; it never downloads or installs anything.</summary>
public static class UpdateScanner
{
    public static readonly string[] Columns = { "c.update", "c.category", "c.current", "c.candidate", "c.source", "c.importance", "c.size", "c.restart" };

    public static TableResult Scan()
    {
        var res = new TableResult();
        bool anyFail = false, anyOk = false;
        try { Winget(res); anyOk = true; } catch (Exception ex) { anyFail = true; res.Notes.Add($"[?] winget: {ex.Message}"); }
        try { WindowsUpdate(res); anyOk = true; } catch (Exception ex) { anyFail = true; res.Notes.Add($"[?] Windows Update: {Loc.T("upd.wuFailed")} ({ex.Message.Trim()})"); }
        res.Notes.Add((Inventory.PendingReboot() ? "[?] " : "[OK] ") + Loc.T("l.pendingReboot") + ": " + Loc.YesNo(Inventory.PendingReboot()));
        res.Notes.Add(Loc.T("upd.note"));
        res.Status = anyFail ? (anyOk ? OpStatus.PartiallySucceeded : OpStatus.Failed) : OpStatus.Succeeded;
        return res;
    }

    static void Winget(TableResult res)
    {
        var psi = new ProcessStartInfo("winget", "upgrade --include-unknown --accept-source-agreements --disable-interactivity")
        { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8 };
        Process p;
        try { p = Process.Start(psi) ?? throw new InvalidOperationException("winget"); }
        catch (System.ComponentModel.Win32Exception) { res.Notes.Add("[--] " + Loc.T("upd.noWinget")); return; }
        using (p)
        {
            var outTask = p.StandardOutput.ReadToEndAsync();
            _ = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(120000)) { try { p.Kill(true); } catch { } throw new TimeoutException(Loc.T("upd.timeout")); }
            var (pk, skipped) = WingetParser.Parse(outTask.Result.Split('\n').Select(l => l.TrimEnd('\r')));
            foreach (var x in pk) res.Rows.Add(new[] { x.Name, Loc.T("cat.app"), x.Current, x.Available, "WinGet · " + x.Source, "", "", "" });
            res.Notes.Add($"[OK] WinGet: {pk.Count} {Loc.T("upd.found")}");
            if (skipped > 0) res.Notes.Add($"[?] {skipped} {Loc.T("upd.skipped")}");
        }
    }

    /// <summary>Asks the Windows Update Agent what it offers for this PC (software and drivers). Search only.</summary>
    static void WindowsUpdate(TableResult res)
    {
        var type = Type.GetTypeFromProgID("Microsoft.Update.Session") ?? throw new NotSupportedException("Windows Update Agent");
        dynamic session = Activator.CreateInstance(type)!;
        session.ClientApplicationID = "MahmutCandan PC Care PRO";
        dynamic searcher = session.CreateUpdateSearcher();
        dynamic result = searcher.Search("IsInstalled=0 and IsHidden=0");
        int count = (int)result.Updates.Count, drivers = 0;
        for (int i = 0; i < count; i++)
        {
            dynamic u = result.Updates.Item(i);
            bool isDriver = (int)u.Type == 2;
            if (isDriver) drivers++;
            string title = (string)u.Title;
            string severity = ""; try { severity = (string)(u.MsrcSeverity ?? ""); } catch { }
            bool optional = false; try { optional = (bool)u.BrowseOnly; } catch { }
            string size = ""; try { decimal max = (decimal)u.MaxDownloadSize; if (max > 0) size = Fmt.Bytes((ulong)max) ?? ""; } catch { }
            string reboot = ""; try { int rb = (int)u.InstallationBehavior.RebootBehavior; reboot = rb == 1 ? Loc.T("yes") : rb == 2 ? Loc.T("upd.maybe") : Loc.T("no"); } catch { }
            var importance = optional ? Loc.T("upd.optional") : severity.Length > 0 ? severity : Loc.T("upd.recommended");
            res.Rows.Add(new[] { title, isDriver ? Loc.T("cat.driver") : "Windows", "", "", "Windows Update", importance, size, reboot });
        }
        res.Notes.Add($"[OK] Windows Update: {count - drivers} Windows, {drivers} {Loc.T("upd.driversFound")}");
    }
}
