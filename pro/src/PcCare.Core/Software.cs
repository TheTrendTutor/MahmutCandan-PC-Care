using System.Diagnostics;
using System.Text;
using Microsoft.Win32;

namespace PcCare.Core;

/// <summary>Installed programs, read from the uninstall registry keys (read-only).</summary>
public static class InstalledPrograms
{
    public static readonly string[] Columns = { "c.program", "c.version", "c.publisher", "c.installed", "c.size", "c.scope", "c.arch" };

    /// <summary>Formats the registry's yyyyMMdd install date; anything else is "not recorded", not a guess.</summary>
    public static string FormatInstallDate(string? raw) =>
        raw is { Length: 8 } && raw.All(char.IsDigit) ? $"{raw[..4]}-{raw.Substring(4, 2)}-{raw.Substring(6, 2)}" : "";

    public static TableResult Scan()
    {
        var res = new TableResult();
        int unreadable = 0, roots = 0;
        // Each registry location is a separate installation record. Entries are NOT merged by name: the same program
        // installed per-user and per-machine, or as 32-bit and 64-bit, is two installations and is shown as two rows.
        void Read(RegistryHive hive, RegistryView view, string scope, string arch)
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(hive, view);
                using var key = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
                if (key is null) return;
                roots++;
                foreach (var sub in key.GetSubKeyNames())
                {
                    try
                    {
                        using var k = key.OpenSubKey(sub);
                        if (k is null) { unreadable++; continue; }
                        var name = Convert.ToString(k.GetValue("DisplayName"))?.Trim();
                        if (string.IsNullOrEmpty(name)) continue;
                        if (Convert.ToInt32(k.GetValue("SystemComponent") ?? 0) == 1) continue;
                        if (k.GetValue("ParentKeyName") is not null) continue;   // patches and sub-components
                        var sizeKb = k.GetValue("EstimatedSize");
                        var size = sizeKb is null ? "" : Fmt.Bytes(Convert.ToUInt64(sizeKb) * 1024) ?? "";
                        // identity = where it is registered + its product code / key name
                        res.AddRow($"{hive}|{view}|{sub}", name, Convert.ToString(k.GetValue("DisplayVersion")) ?? "", Convert.ToString(k.GetValue("Publisher")) ?? "",
                            FormatInstallDate(Convert.ToString(k.GetValue("InstallDate"))), size, scope, arch);
                    }
                    catch { unreadable++; }
                }
            }
            catch { unreadable++; }
        }
        bool os64 = Environment.Is64BitOperatingSystem;
        Read(RegistryHive.LocalMachine, RegistryView.Registry64, Loc.T("scope.machine"), os64 ? "64-bit" : "32-bit");
        if (os64) Read(RegistryHive.LocalMachine, RegistryView.Registry32, Loc.T("scope.machine"), "32-bit");
        Read(RegistryHive.CurrentUser, RegistryView.Default, Loc.T("scope.user"), "");
        var order = Enumerable.Range(0, res.Rows.Count).OrderBy(i => res.Rows[i][0], StringComparer.CurrentCultureIgnoreCase).ToList();
        var rows = order.Select(i => res.Rows[i]).ToList(); var ids = order.Select(i => res.RowIds[i]).ToList();
        res.Rows.Clear(); res.Rows.AddRange(rows); res.RowIds.Clear(); res.RowIds.AddRange(ids);
        res.Sources.Add(new SourceStatus(Loc.T("src.registry"), roots == 0 ? OpStatus.Failed : unreadable > 0 ? OpStatus.PartiallySucceeded : OpStatus.Succeeded,
            roots == 0 ? Loc.T("sw.unreadableAll") : unreadable > 0 ? $"{unreadable} {Loc.T("sw.unreadable")}" : $"{res.Rows.Count} {Loc.T("sw.records")}"));
        res.Status = TableResult.Combine(res.Sources);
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

/// <summary>What running an external tool produced: the facts needed to tell "nothing found" from "did not work".</summary>
public sealed record ToolRun(bool Started, bool TimedOut, int ExitCode, string StdOut, string StdErr);

/// <summary>Read-only update scan. It lists what is available; it never downloads or installs anything.</summary>
public static class UpdateScanner
{
    public static readonly string[] Columns = { "c.update", "c.category", "c.current", "c.candidate", "c.source", "c.importance", "c.size", "c.restart" };
    public const int WindowsUpdateTimeoutSeconds = 180;

    /// <param name="acceptWingetAgreements">Pass true only after the user has agreed to the WinGet source terms.
    /// Without it WinGet is asked without accepting anything; if it then refuses, that is reported, not hidden.</param>
    public static TableResult Scan(bool acceptWingetAgreements)
    {
        var res = new TableResult();
        res.Sources.Add(Winget(res, RunWinget(acceptWingetAgreements), acceptWingetAgreements));
        res.Sources.Add(WindowsUpdateWithTimeout(res));
        var need = Inventory.Classify(Inventory.ReadRebootIndicators());
        res.Notes.Add((need is Inventory.RebootNeed.None or Inventory.RebootNeed.FileOperationsOnly ? "[OK] " : "[?] ") + Loc.T("l.pendingReboot") + ": " + Inventory.RebootText(need));
        res.Notes.Add(Loc.T("upd.note"));
        res.Status = TableResult.Combine(res.Sources);
        return res;
    }

    public static ToolRun RunWinget(bool acceptAgreements)
    {
        var args = "upgrade --include-unknown --disable-interactivity" + (acceptAgreements ? " --accept-source-agreements" : "");
        var psi = new ProcessStartInfo("winget", args)
        { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        Process? p;
        try { p = Process.Start(psi); }
        catch (System.ComponentModel.Win32Exception) { return new ToolRun(false, false, -1, "", ""); }
        if (p is null) return new ToolRun(false, false, -1, "", "");
        using (p)
        {
            var o = p.StandardOutput.ReadToEndAsync(); var e = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(120000)) { try { p.Kill(true); } catch { } return new ToolRun(true, true, -1, "", ""); }
            p.WaitForExit();
            return new ToolRun(true, false, p.ExitCode, o.Result, e.Result);
        }
    }

    /// <summary>Turns a WinGet run into rows and a status. Pure, so every failure mode has a test.</summary>
    public static SourceStatus Winget(TableResult res, ToolRun run, bool agreementsAccepted)
    {
        const string name = "WinGet";
        if (!run.Started) return new SourceStatus(name, OpStatus.NotSupported, Loc.T("upd.noWinget"));
        if (run.TimedOut) return new SourceStatus(name, OpStatus.Failed, Loc.T("upd.timeout"));
        var lines = run.StdOut.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        var (pk, skipped) = WingetParser.Parse(lines);
        // 0x8A15002B = "no applicable upgrade": a normal answer, not an error.
        bool nothingFound = run.ExitCode == unchecked((int)0x8A15002B);
        if (run.ExitCode != 0 && !nothingFound)
        {
            var detail = (run.StdErr + "\n" + run.StdOut).Split('\n').Select(l => l.Trim()).LastOrDefault(l => l.Length > 3 && !l.All(c => c is '-' or '\\' or '|' or '/' or ' ')) ?? "";
            if (detail.Length > 160) detail = detail[..160];
            var hint = agreementsAccepted ? "" : " " + Loc.T("upd.agreementHint");
            return new SourceStatus(name, OpStatus.Failed, $"{Loc.T("upd.wingetFailed")} 0x{run.ExitCode:X8}. {detail}{hint}".Trim());
        }
        foreach (var x in pk) res.AddRow("winget|" + x.Source + "|" + x.Id, x.Name, Loc.T("cat.app"), x.Current, x.Available, "WinGet · " + x.Source, "", "", "");
        return skipped > 0
            ? new SourceStatus(name, OpStatus.PartiallySucceeded, $"{pk.Count} {Loc.T("upd.found")}; {skipped} {Loc.T("upd.skipped")}")
            : new SourceStatus(name, OpStatus.Succeeded, $"{pk.Count} {Loc.T("upd.found")}");
    }

    /// <summary>Maps a Windows Update search result code (OperationResultCode) to our status.</summary>
    public static OpStatus MapWuResult(int resultCode, int warningCount) => resultCode switch
    {
        2 => warningCount > 0 ? OpStatus.PartiallySucceeded : OpStatus.Succeeded,
        3 => OpStatus.PartiallySucceeded,   // succeeded with errors
        5 => OpStatus.Cancelled,
        4 => OpStatus.Failed,
        _ => OpStatus.Unknown               // 0 not started, 1 in progress: not a finished answer
    };

    static SourceStatus WindowsUpdateWithTimeout(TableResult res)
    {
        const string name = "Windows Update";
        var rows = new List<(string id, string[] cells)>();
        SourceStatus? status = null;
        // The agent call cannot be cancelled, so it runs on its own thread and is abandoned after the time limit.
        var t = new Thread(() =>
        {
            try { status = WindowsUpdate(rows); }
            catch (Exception ex) { status = new SourceStatus(name, OpStatus.Failed, $"{Loc.T("upd.wuFailed")}: {ex.Message.Trim()}"); }
        }) { IsBackground = true, Name = "wu-search" };
        t.SetApartmentState(ApartmentState.MTA);
        t.Start();
        if (!t.Join(TimeSpan.FromSeconds(WindowsUpdateTimeoutSeconds))) return new SourceStatus(name, OpStatus.Failed, Loc.T("upd.timeout"));
        foreach (var (id, cells) in rows) res.AddRow(id, cells);
        return status ?? new SourceStatus(name, OpStatus.Unknown, Loc.T("unknown"));
    }

    /// <summary>Asks the Windows Update Agent what it offers for this PC (software and drivers). Search only.</summary>
    static SourceStatus WindowsUpdate(List<(string id, string[] cells)> rows)
    {
        const string name = "Windows Update";
        var type = Type.GetTypeFromProgID("Microsoft.Update.Session");
        if (type is null) return new SourceStatus(name, OpStatus.NotSupported, Loc.T("notSupported"));
        object? sessionObj = null, searcherObj = null, resultObj = null;
        try
        {
            sessionObj = Activator.CreateInstance(type)!;
            dynamic session = sessionObj;
            session.ClientApplicationID = "MahmutCandan PC Care PRO";
            searcherObj = session.CreateUpdateSearcher();
            dynamic searcher = searcherObj!;
            resultObj = searcher.Search("IsInstalled=0 and IsHidden=0");
            dynamic result = resultObj!;
            int code = (int)result.ResultCode;
            int warnings = 0; try { warnings = (int)result.Warnings.Count; } catch { }
            int count = (int)result.Updates.Count, drivers = 0;
            for (int i = 0; i < count; i++)
            {
                dynamic u = result.Updates.Item(i);
                bool isDriver = (int)u.Type == 2;
                if (isDriver) drivers++;
                string title = (string)u.Title;
                // UpdateID + revision identify exactly this offer; kept for the future install plan.
                string id = "wu|"; try { id += (string)u.Identity.UpdateID + "|" + (int)u.Identity.RevisionNumber; } catch { }
                string severity = ""; try { severity = (string)(u.MsrcSeverity ?? ""); } catch { }
                bool optional = false; try { optional = (bool)u.BrowseOnly; } catch { }
                string size = ""; try { decimal max = (decimal)u.MaxDownloadSize; if (max > 0) size = Fmt.Bytes((ulong)max) ?? ""; } catch { }
                string reboot = ""; try { int rb = (int)u.InstallationBehavior.RebootBehavior; reboot = rb == 1 ? Loc.T("yes") : rb == 2 ? Loc.T("upd.maybe") : Loc.T("no"); } catch { }
                var importance = optional ? Loc.T("upd.optional") : severity.Length > 0 ? severity : Loc.T("upd.recommended");
                rows.Add((id, new[] { title, isDriver ? Loc.T("cat.driver") : "Windows", "", "", "Windows Update", importance, size, reboot }));
            }
            var st = MapWuResult(code, warnings);
            var msg = $"{count - drivers} Windows, {drivers} {Loc.T("upd.driversFound")}" + (st == OpStatus.Succeeded ? "" : $" · {Loc.T("upd.wuCode")} {code}, {warnings} {Loc.T("upd.wuWarnings")}");
            return new SourceStatus(name, st, msg);
        }
        finally
        {
            foreach (var o in new[] { resultObj, searcherObj, sessionObj })
                if (o is not null && System.Runtime.InteropServices.Marshal.IsComObject(o)) { try { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(o); } catch { } }
        }
    }
}
