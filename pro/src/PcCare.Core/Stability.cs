using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace PcCare.Core;

/// <summary>Windows stop codes ("blue screen" codes) with a plain hint about where to look first.</summary>
public static class BugCheck
{
    static readonly Dictionary<uint, (string name, string area)> Known = new()
    {
        [0x0A] = ("IRQL_NOT_LESS_OR_EQUAL", "driver"), [0x1A] = ("MEMORY_MANAGEMENT", "memory"), [0x1E] = ("KMODE_EXCEPTION_NOT_HANDLED", "driver"),
        [0x19] = ("BAD_POOL_HEADER", "driver"), [0x24] = ("NTFS_FILE_SYSTEM", "disk"), [0x3B] = ("SYSTEM_SERVICE_EXCEPTION", "driver"),
        [0x50] = ("PAGE_FAULT_IN_NONPAGED_AREA", "memory"), [0x7A] = ("KERNEL_DATA_INPAGE_ERROR", "disk"), [0x7E] = ("SYSTEM_THREAD_EXCEPTION_NOT_HANDLED", "driver"),
        [0x9F] = ("DRIVER_POWER_STATE_FAILURE", "driver"), [0xC2] = ("BAD_POOL_CALLER", "driver"), [0xD1] = ("DRIVER_IRQL_NOT_LESS_OR_EQUAL", "driver"),
        [0xEF] = ("CRITICAL_PROCESS_DIED", "system"), [0x101] = ("CLOCK_WATCHDOG_TIMEOUT", "hardware"), [0x116] = ("VIDEO_TDR_FAILURE", "gpu"),
        [0x119] = ("VIDEO_SCHEDULER_INTERNAL_ERROR", "gpu"), [0x124] = ("WHEA_UNCORRECTABLE_ERROR", "hardware"), [0x133] = ("DPC_WATCHDOG_VIOLATION", "driver"),
        [0x139] = ("KERNEL_SECURITY_CHECK_FAILURE", "driver"), [0x154] = ("UNEXPECTED_STORE_EXCEPTION", "disk"), [0x1CA] = ("SYNTHETIC_WATCHDOG_TIMEOUT", "hardware"),
        [0xC000021A] = ("WINLOGON_FATAL_ERROR", "system"), [0x7B] = ("INACCESSIBLE_BOOT_DEVICE", "disk"), [0xF4] = ("CRITICAL_OBJECT_TERMINATION", "system"),
    };

    /// <summary>Reads the stop code from the text Windows logs, e.g. "0x0000003b (0x00000000c0000005, ...)".</summary>
    public static uint? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var m = Regex.Match(text, @"0x([0-9A-Fa-f]{1,16})");
        if (m.Success && ulong.TryParse(m.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v) && v <= uint.MaxValue) return (uint)v;
        return uint.TryParse(text.Trim(), out var dec) ? dec : null;
    }

    public static string Name(uint code) => Known.TryGetValue(code, out var k) ? k.name : "";
    /// <summary>"driver", "memory", "disk", "gpu", "hardware", "system" or "" when the code is not in the list.</summary>
    public static string Area(uint code) => Known.TryGetValue(code, out var k) ? k.area : "";
    public static string Format(uint code) => $"0x{code:X}" + (Name(code).Length > 0 ? " " + Name(code) : "");
}

/// <summary>Crashes and unexpected shutdowns from the Windows System log (read-only).</summary>
public static class StabilityHistory
{
    public static readonly string[] Columns = { "c.time", "c.event", "c.stopCode", "c.hint" };
    public const int Days = 90, MaxEvents = 300;

    public static TableResult Scan()
    {
        var res = new TableResult();
        int crashes = 0, power = 0, dirty = 0;
        try
        {
            long ms = Days * 86400000L;
            var q = new EventLogQuery("System", PathType.LogName,
                "*[System[(" +
                "(Provider[@Name='Microsoft-Windows-Kernel-Power'] and EventID=41) or " +
                "(Provider[@Name='Microsoft-Windows-WER-SystemErrorReporting'] and EventID=1001) or " +
                "(Provider[@Name='EventLog'] and EventID=6008)" +
                $") and TimeCreated[timediff(@SystemTime) <= {ms}]]]") { ReverseDirection = true };
            using var reader = new EventLogReader(q);
            int n = 0;
            for (var e = reader.ReadEvent(); e is not null && n < MaxEvents; e = reader.ReadEvent(), n++)
            {
                using (e)
                {
                    string first = ""; try { first = Convert.ToString(e.Properties.Count > 0 ? e.Properties[0].Value : "") ?? ""; } catch { }
                    string time = e.TimeCreated?.ToString("yyyy-MM-dd HH:mm") ?? "";
                    string id = $"{e.ProviderName}|{e.Id}|{e.RecordId}";
                    if (e.Id == 1001)
                    {
                        crashes++;
                        var code = BugCheck.Parse(first);
                        res.AddRow(id, time, Loc.T("stab.bugcheck"), code is null ? "" : BugCheck.Format(code.Value), code is null ? "" : Hint(code.Value));
                    }
                    else if (e.Id == 41)
                    {
                        power++;
                        var code = BugCheck.Parse(first);
                        bool hasCode = code is > 0;
                        res.AddRow(id, time, Loc.T("stab.kp41"), hasCode ? BugCheck.Format(code!.Value) : "", hasCode ? Hint(code!.Value) : Loc.T("stab.kp41Hint"));
                    }
                    else { dirty++; res.AddRow(id, time, Loc.T("stab.6008"), "", Loc.T("stab.6008Hint")); }
                }
            }
            res.Sources.Add(new SourceStatus(Loc.T("src.systemLog"), OpStatus.Succeeded, $"{Days} {Loc.T("d.days")}: {crashes} {Loc.T("stab.crashes")}, {power} {Loc.T("stab.powerLoss")}, {dirty} {Loc.T("stab.dirty")}"));
        }
        catch (Exception ex) { res.Sources.Add(new SourceStatus(Loc.T("src.systemLog"), OpStatus.Failed, ex.Message)); }
        res.Status = TableResult.Combine(res.Sources);
        res.Notes.Add(Loc.T("stab.note"));
        return res;
    }

    static string Hint(uint code) => BugCheck.Area(code) is { Length: > 0 } a ? Loc.T("stab.area." + a) : Loc.T("stab.area.unknown");
}

/// <summary>Programs that start with Windows, with their real on/off state (read-only).</summary>
public static class StartupItems
{
    public static readonly string[] Columns = { "c.program", "c.state", "c.command", "c.location", "c.scope" };

    /// <summary>Windows stores "disabled in Task Manager" as a small binary value: an even first byte means enabled, odd means disabled.
    /// No value at all means the user never switched it off.</summary>
    public static bool IsEnabled(byte[]? approved) => approved is null || approved.Length == 0 || approved[0] % 2 == 0;

    static bool? Approved(string name)
    {
        try
        {
            foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
                foreach (var sub in new[] { "Run", "Run32", "StartupFolder" })
                {
                    using var k = hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\" + sub);
                    if (k?.GetValue(name) is byte[] b) return IsEnabled(b);
                    if (k?.GetValue(name + ".lnk") is byte[] b2) return IsEnabled(b2);
                }
            return true;
        }
        catch { return null; }
    }

    public static TableResult Scan()
    {
        var res = new TableResult();
        var rows = Wmi.Query(@"root\cimv2", "Win32_StartupCommand", null, out var st);
        if (rows is null) { res.Sources.Add(new SourceStatus(Loc.T("src.startup"), OpStatus.Failed, st.ToString())); res.Status = OpStatus.Failed; return res; }
        int off = 0;
        foreach (var r in rows.OrderBy(r => r.Str("Name"), StringComparer.CurrentCultureIgnoreCase))
        {
            var name = r.Str("Name") ?? "";
            if (name.Length == 0) continue;
            var on = Approved(name);
            if (on == false) off++;
            var user = r.Str("User") ?? "";
            bool machine = (r.Str("Location") ?? "").StartsWith("HKLM", StringComparison.OrdinalIgnoreCase) || user.Equals("Public", StringComparison.OrdinalIgnoreCase) || user.Length == 0;
            res.AddRow((r.Str("Location") ?? "") + "|" + name, name, on is null ? Loc.T("unknown") : Loc.OnOff(on), r.Str("Command") ?? "", r.Str("Location") ?? "", machine ? Loc.T("scope.machine") : Loc.T("scope.user"));
        }
        res.Sources.Add(new SourceStatus(Loc.T("src.startup"), OpStatus.Succeeded, $"{res.Rows.Count} {Loc.T("sw.records")}, {off} {Loc.T("start.off")}"));
        res.Status = TableResult.Combine(res.Sources);
        res.Notes.Add(Loc.T("start.note"));
        return res;
    }
}
