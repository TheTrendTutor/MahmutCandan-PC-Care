using System.Diagnostics.Eventing.Reader;

namespace PcCare.Core;

/// <summary>Raw measurements for the health score. Null always means "could not be measured".</summary>
public sealed class HealthInputs
{
    public bool? RealtimeProtection { get; set; }
    /// <summary>False when Defender is not the active antivirus: its values are then not scored.</summary>
    public bool? DefenderManaged { get; set; }
    public int? SignatureAgeDays { get; set; }
    public bool? FirewallAllOn { get; set; }
    public bool? SecureBoot { get; set; }
    public bool? DisksHealthy { get; set; }
    public int? MinFreePercent { get; set; }
    public int? BatteryHealthPercent { get; set; }
    public bool HasBattery { get; set; }
    public int? UnexpectedShutdowns14d { get; set; }
    public bool? PendingReboot { get; set; }
    public int? UptimeDays { get; set; }
    public int? RamUsedPercent { get; set; }
    public int? StartupCount { get; set; }
}

public enum Severity { Info, Warning, Critical }
public sealed record Finding(Severity Severity, string Text, string Area);

public sealed class HealthResult
{
    public int? Overall { get; set; }
    public int? Security { get; set; }
    public int? Performance { get; set; }
    public int? Hardware { get; set; }
    public int? Stability { get; set; }
    public int Measured { get; set; }
    public int Total { get; set; }
    /// <summary>True when fewer than half of the inputs could be measured: no overall score is given then.</summary>
    public bool InsufficientData { get; set; }
    public List<Finding> Findings { get; } = new();
}

/// <summary>Pure scoring logic: no system access, fully unit-testable.</summary>
public static class HealthEngine
{
    public static HealthResult Score(HealthInputs i)
    {
        var r = new HealthResult();
        void Count(bool known) { r.Total++; if (known) r.Measured++; }

        // --- security
        int sec = 100; int secKnown = 0;
        if (i.DefenderManaged != false)
        {
            Count(i.RealtimeProtection is not null);
            if (i.RealtimeProtection is not null) { secKnown++; if (!i.RealtimeProtection.Value) { sec -= 40; r.Findings.Add(new(Severity.Critical, Loc.T("f.rtp"), "security")); } }
            Count(i.SignatureAgeDays is not null);
            if (i.SignatureAgeDays is int age) { secKnown++; if (age > 14) { sec -= 25; r.Findings.Add(new(Severity.Warning, Loc.T("f.sig", age), "security")); } else if (age > 3) { sec -= 10; r.Findings.Add(new(Severity.Info, Loc.T("f.sig", age), "security")); } }
        }
        Count(i.FirewallAllOn is not null);
        if (i.FirewallAllOn is not null) { secKnown++; if (!i.FirewallAllOn.Value) { sec -= 25; r.Findings.Add(new(Severity.Critical, Loc.T("f.fw"), "security")); } }
        Count(i.SecureBoot is not null);
        if (i.SecureBoot is not null) { secKnown++; if (!i.SecureBoot.Value) { sec -= 10; r.Findings.Add(new(Severity.Info, Loc.T("f.sb"), "security")); } }
        r.Security = secKnown == 0 ? null : Math.Max(0, sec);

        // --- hardware and storage
        int hw = 100; int hwKnown = 0;
        Count(i.DisksHealthy is not null);
        if (i.DisksHealthy is not null) { hwKnown++; if (!i.DisksHealthy.Value) { hw -= 60; r.Findings.Add(new(Severity.Critical, Loc.T("f.diskHealth"), "hardware")); } }
        Count(i.MinFreePercent is not null);
        if (i.MinFreePercent is int free) { hwKnown++; if (free < 10) { hw -= 25; r.Findings.Add(new(Severity.Warning, Loc.T("f.diskFree", free), "hardware")); } else if (free < 20) { hw -= 10; r.Findings.Add(new(Severity.Info, Loc.T("f.diskFree", free), "hardware")); } }
        if (i.HasBattery)
        {
            Count(i.BatteryHealthPercent is not null);
            if (i.BatteryHealthPercent is int bh) { hwKnown++; if (bh < 60) { hw -= 10; r.Findings.Add(new(Severity.Info, Loc.T("f.battery", bh), "hardware")); } }
        }
        r.Hardware = hwKnown == 0 ? null : Math.Max(0, hw);

        // --- stability
        int st = 100; int stKnown = 0;
        Count(i.UnexpectedShutdowns14d is not null);
        if (i.UnexpectedShutdowns14d is int n) { stKnown++; if (n > 0) { st -= Math.Min(60, 15 * n); r.Findings.Add(new(Severity.Warning, Loc.T("f.crash", n), "stability")); } }
        Count(i.PendingReboot is not null);
        if (i.PendingReboot is not null) { stKnown++; if (i.PendingReboot.Value) { st -= 5; r.Findings.Add(new(Severity.Info, Loc.T("f.reboot"), "stability")); } }
        Count(i.UptimeDays is not null);
        if (i.UptimeDays is int up) { stKnown++; if (up > 14) { st -= 5; r.Findings.Add(new(Severity.Info, Loc.T("f.uptime", up), "stability")); } }
        r.Stability = stKnown == 0 ? null : Math.Max(0, st);

        // --- performance
        int pf = 100; int pfKnown = 0;
        Count(i.RamUsedPercent is not null);
        if (i.RamUsedPercent is int ram) { pfKnown++; if (ram > 90) { pf -= 20; r.Findings.Add(new(Severity.Warning, Loc.T("f.ram", ram), "performance")); } else if (ram > 80) { pf -= 10; r.Findings.Add(new(Severity.Info, Loc.T("f.ram", ram), "performance")); } }
        Count(i.StartupCount is not null);
        if (i.StartupCount is int sc) { pfKnown++; if (sc > 15) { pf -= 10; r.Findings.Add(new(Severity.Info, Loc.T("f.startup", sc), "performance")); } }
        if (i.MinFreePercent is int f2 && f2 < 10) pf -= 10;
        r.Performance = pfKnown == 0 ? null : Math.Max(0, pf);

        // --- overall: weighted average of the sub-scores that could be measured
        double sum = 0, weight = 0;
        void Add(int? v, double w) { if (v is not null) { sum += v.Value * w; weight += w; } }
        Add(r.Security, 0.30); Add(r.Stability, 0.30); Add(r.Hardware, 0.25); Add(r.Performance, 0.15);
        r.Overall = weight == 0 ? null : (int)Math.Round(sum / weight);
        // Not enough evidence: say "cannot be calculated" instead of presenting a number.
        if (r.Total > 0 && r.Measured * 2 < r.Total) { r.InsufficientData = true; r.Overall = null; }
        if (r.Overall is not null && r.Security is null) r.Findings.Add(new(Severity.Warning, Loc.T("f.secUnknown"), "security"));
        r.Findings.Sort((a, b) => b.Severity.CompareTo(a.Severity));
        return r;
    }
}

/// <summary>Reads the measurements from the system (read-only).</summary>
public static class HealthCollector
{
    public static HealthInputs Collect()
    {
        var h = new HealthInputs();
        Try(() =>
        {
            var d = Wmi.Query(@"root\Microsoft\Windows\Defender", "MSFT_MpComputerStatus")?.FirstOrDefault();
            if (d is null) return;
            var enabled = d.Flag("AntivirusEnabled");
            h.DefenderManaged = enabled;
            if (enabled == true)
            {
                h.RealtimeProtection = d.Flag("RealTimeProtectionEnabled");
                var upd = d.Date("AntivirusSignatureLastUpdated");
                if (upd is not null) h.SignatureAgeDays = Math.Max(0, (int)(DateTime.Now - upd.Value).TotalDays);
            }
        });
        Try(() =>
        {
            var fw = Wmi.Query(@"root\StandardCimv2", "MSFT_NetFirewallProfile");
            if (fw is null || fw.Count == 0) return;
            h.FirewallAllOn = fw.All(p => p.Num("Enabled") == 1UL);
        });
        Try(() => h.SecureBoot = Inventory.SecureBoot());
        Try(() =>
        {
            var disks = Inventory.PhysicalDisks();
            if (disks is null || disks.Count == 0 || disks.Any(d => d.Health is null)) return;
            h.DisksHealthy = disks.All(d => d.Health == 0);
        });
        Try(() =>
        {
            var vols = Wmi.Query(@"root\cimv2", "Win32_LogicalDisk", "DriveType=3");
            if (vols is null) return;
            int? min = null;
            foreach (var v in vols)
            {
                var size = v.Num("Size"); var free = v.Num("FreeSpace");
                if (size is null or 0 || free is null) continue;
                var p = (int)Math.Round(free.Value * 100.0 / size.Value);
                if (min is null || p < min) min = p;
            }
            h.MinFreePercent = min;
        });
        Try(() =>
        {
            var b = Inventory.ReadBattery();
            h.HasBattery = b is not null;
            h.BatteryHealthPercent = b?.HealthPercent;
        });
        Try(() => h.UnexpectedShutdowns14d = CountKernelPower41(14));
        Try(() => h.PendingReboot = Inventory.PendingReboot());
        Try(() =>
        {
            var os = Wmi.Query(@"root\cimv2", "Win32_OperatingSystem")?.FirstOrDefault();
            if (os is null) return;
            var boot = os.Date("LastBootUpTime");
            if (boot is not null) h.UptimeDays = Math.Max(0, (int)(DateTime.Now - boot.Value).TotalDays);
            var total = os.Num("TotalVisibleMemorySize"); var free = os.Num("FreePhysicalMemory");
            if (total is not null && total > 0 && free is not null) h.RamUsedPercent = (int)Math.Round(100 - free.Value * 100.0 / total.Value);
        });
        Try(() => h.StartupCount = Wmi.Query(@"root\cimv2", "Win32_StartupCommand")?.Count);
        return h;
    }

    static void Try(Action a) { try { a(); } catch { } }

    /// <summary>Kernel-Power 41 = the system restarted without a clean shutdown. Null when the log cannot be read.</summary>
    public static int? CountKernelPower41(int days)
    {
        try
        {
            long ms = days * 86400000L;
            var q = new EventLogQuery("System", PathType.LogName,
                $"*[System[Provider[@Name='Microsoft-Windows-Kernel-Power'] and (EventID=41) and TimeCreated[timediff(@SystemTime) <= {ms}]]]");
            using var reader = new EventLogReader(q);
            int n = 0;
            for (var e = reader.ReadEvent(); e is not null; e = reader.ReadEvent()) { n++; e.Dispose(); }
            return n;
        }
        catch { return null; }
    }
}
