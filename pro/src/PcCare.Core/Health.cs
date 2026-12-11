using System.Diagnostics.Eventing.Reader;

namespace PcCare.Core;

/// <summary>Raw measurements for the health score. Null always means "could not be measured".</summary>
public sealed class HealthInputs
{
    /// <summary>Is some antivirus actively protecting this PC? Defender real-time protection, or a third-party product
    /// that Windows Security Center reports as enabled. Null when neither could be verified.</summary>
    public bool? ProtectionActive { get; set; }
    /// <summary>Where the protection answer came from ("Defender", a product name) - shown as evidence.</summary>
    public string? ProtectionSource { get; set; }
    /// <summary>Only set when Defender is the active engine; third-party definitions cannot be read.</summary>
    public int? SignatureAgeDays { get; set; }
    public bool? FirewallAllOn { get; set; }
    public bool? SecureBoot { get; set; }
    public bool? DisksHealthy { get; set; }
    public int? MinFreePercent { get; set; }
    /// <summary>Null = could not determine whether a battery exists.</summary>
    public bool? HasBattery { get; set; }
    public int? BatteryHealthPercent { get; set; }
    public int? UnexpectedShutdowns14d { get; set; }
    public bool? PendingReboot { get; set; }
    public int? UptimeDays { get; set; }
    public int? RamUsedPercent { get; set; }
    public int? StartupCount { get; set; }
    /// <summary>Is Windows activated? Null when the licence could not be read.</summary>
    public bool? WindowsActivated { get; set; }
}

public enum Severity { Info, Warning, Critical }
public sealed record Finding(Severity Severity, string Text, string Area);
/// <summary>How many inputs of a category could actually be measured.</summary>
public readonly record struct Coverage(int Measured, int Total)
{
    public override string ToString() => $"{Measured} / {Total}";
}

public sealed class HealthResult
{
    public int? Overall { get; set; }
    public int? Security { get; set; }
    public int? Performance { get; set; }
    public int? Hardware { get; set; }
    public int? Stability { get; set; }
    public Coverage SecurityCoverage { get; set; }
    public Coverage PerformanceCoverage { get; set; }
    public Coverage HardwareCoverage { get; set; }
    public Coverage StabilityCoverage { get; set; }
    public int Measured => SecurityCoverage.Measured + PerformanceCoverage.Measured + HardwareCoverage.Measured + StabilityCoverage.Measured;
    public int Total => SecurityCoverage.Total + PerformanceCoverage.Total + HardwareCoverage.Total + StabilityCoverage.Total;
    /// <summary>True when fewer than half of the inputs could be measured: no overall score is given then.</summary>
    public bool InsufficientData { get; set; }
    /// <summary>True when a critical finding limited the overall score so it cannot read as "good".</summary>
    public bool CappedByCritical { get; set; }
    public List<Finding> Findings { get; } = new();
}

/// <summary>Pure scoring logic: no system access, fully unit-testable. Every rule is listed here and nowhere else.</summary>
public static class HealthEngine
{
    /// <summary>With a critical finding the overall score is limited to this value ("needs maintenance" range).</summary>
    public const int CriticalCap = 64;

    sealed class Cat
    {
        public int Score = 100, Measured, Total;
        public void Count(bool known) { Total++; if (known) Measured++; }
        public Coverage Coverage => new(Measured, Total);
        public int? Value => Measured == 0 ? null : Math.Max(0, Score);
    }

    public static HealthResult Score(HealthInputs i)
    {
        var r = new HealthResult();
        void Add(Severity s, string text, string area) => r.Findings.Add(new Finding(s, text, area));

        // --- security. Antivirus protection is the critical input: without it there is no security score at all.
        var sec = new Cat();
        sec.Count(i.ProtectionActive is not null);
        if (i.ProtectionActive == false) { sec.Score -= 40; Add(Severity.Critical, Loc.T("f.rtp"), "security"); }
        if (i.SignatureAgeDays is int age)
        {
            sec.Count(true);
            if (age > 14) { sec.Score -= 25; Add(Severity.Warning, Loc.T("f.sig", age), "security"); }
            else if (age > 3) { sec.Score -= 10; Add(Severity.Info, Loc.T("f.sig", age), "security"); }
        }
        sec.Count(i.FirewallAllOn is not null);
        if (i.FirewallAllOn == false) { sec.Score -= 25; Add(Severity.Critical, Loc.T("f.fw"), "security"); }
        sec.Count(i.SecureBoot is not null);
        if (i.SecureBoot == false) { sec.Score -= 10; Add(Severity.Info, Loc.T("f.sb"), "security"); }
        if (i.WindowsActivated is bool activated)   // counted only when it could be read
        {
            sec.Count(true);
            if (!activated) { sec.Score -= 15; Add(Severity.Warning, Loc.T("f.notActivated"), "security"); }
        }
        r.SecurityCoverage = sec.Coverage;
        if (i.ProtectionActive is null)
        {
            r.Security = null;   // never "100" while the most important fact is unknown
            Add(Severity.Warning, Loc.T("f.protUnknown"), "security");
        }
        else r.Security = sec.Value;

        // --- hardware and storage
        var hw = new Cat();
        hw.Count(i.DisksHealthy is not null);
        if (i.DisksHealthy == false) { hw.Score -= 60; Add(Severity.Critical, Loc.T("f.diskHealth"), "hardware"); }
        hw.Count(i.MinFreePercent is not null);
        if (i.MinFreePercent is int free)
        {
            if (free < 10) { hw.Score -= 25; Add(Severity.Warning, Loc.T("f.diskFree", free), "hardware"); }
            else if (free < 20) { hw.Score -= 10; Add(Severity.Info, Loc.T("f.diskFree", free), "hardware"); }
        }
        if (i.HasBattery != false)   // present, or unknown whether present: either way it is an input we tried to read
        {
            hw.Count(i.BatteryHealthPercent is not null);
            if (i.BatteryHealthPercent is int bh && bh < 60) { hw.Score -= 10; Add(Severity.Info, Loc.T("f.battery", bh), "hardware"); }
        }
        r.HardwareCoverage = hw.Coverage; r.Hardware = hw.Value;

        // --- stability
        var st = new Cat();
        st.Count(i.UnexpectedShutdowns14d is not null);
        if (i.UnexpectedShutdowns14d is int n && n > 0) { st.Score -= Math.Min(60, 15 * n); Add(Severity.Warning, Loc.T("f.crash", n), "stability"); }
        st.Count(i.PendingReboot is not null);
        if (i.PendingReboot == true) { st.Score -= 5; Add(Severity.Info, Loc.T("f.reboot"), "stability"); }
        st.Count(i.UptimeDays is not null);
        if (i.UptimeDays is int up && up > 14) { st.Score -= 5; Add(Severity.Info, Loc.T("f.uptime", up), "stability"); }
        r.StabilityCoverage = st.Coverage; r.Stability = st.Value;

        // --- performance
        var pf = new Cat();
        pf.Count(i.RamUsedPercent is not null);
        if (i.RamUsedPercent is int ram)
        {
            if (ram > 90) { pf.Score -= 20; Add(Severity.Warning, Loc.T("f.ram", ram), "performance"); }
            else if (ram > 80) { pf.Score -= 10; Add(Severity.Info, Loc.T("f.ram", ram), "performance"); }
        }
        pf.Count(i.StartupCount is not null);
        if (i.StartupCount is int sc && sc > 15) { pf.Score -= 10; Add(Severity.Info, Loc.T("f.startup", sc), "performance"); }
        if (i.MinFreePercent is int f2 && f2 < 10) pf.Score -= 10;
        r.PerformanceCoverage = pf.Coverage; r.Performance = pf.Value;

        // --- overall: weighted average of the categories that could be measured
        double sum = 0, weight = 0;
        void W(int? v, double w) { if (v is not null) { sum += v.Value * w; weight += w; } }
        W(r.Security, 0.30); W(r.Stability, 0.30); W(r.Hardware, 0.25); W(r.Performance, 0.15);
        r.Overall = weight == 0 ? null : (int)Math.Round(sum / weight);
        if (r.Total > 0 && r.Measured * 2 < r.Total) { r.InsufficientData = true; r.Overall = null; }
        // A critical problem must not hide under a comfortable average.
        if (r.Overall is int o && o > CriticalCap && r.Findings.Any(f => f.Severity == Severity.Critical)) { r.Overall = CriticalCap; r.CappedByCritical = true; }
        r.Findings.Sort((a, b) => b.Severity.CompareTo(a.Severity));
        return r;
    }
}

/// <summary>An antivirus product as registered with Windows Security Center.</summary>
public sealed record AvProduct(string Name, bool? Enabled);

/// <summary>Reads the measurements from the system (read-only).</summary>
public static class HealthCollector
{
    /// <summary>Security Center packs the state into a number; bits 12-15 say whether the product is switched on.</summary>
    public static bool? DecodeWscEnabled(ulong? productState) => productState is null ? null : ((productState.Value >> 12) & 0xF) == 1;

    public static List<AvProduct>? AntivirusProducts(out WmiStatus status)
    {
        var rows = Wmi.Query(@"root\SecurityCenter2", "AntiVirusProduct", null, out status);
        if (rows is null) return null;
        return rows.Where(r => r.Str("displayName") is not null)
                   .Select(r => new AvProduct(r.Str("displayName")!, DecodeWscEnabled(r.Num("productState"))))
                   .GroupBy(p => p.Name).Select(g => new AvProduct(g.Key, g.Any(x => x.Enabled == true) ? true : g.All(x => x.Enabled == false) ? false : null)).ToList();
    }

    /// <summary>Decides whether antivirus protection is active, from Defender's own status and from Security Center.
    /// Pure function so every combination can be tested.</summary>
    public static (bool? active, string? source, int? signatureAgeDays) DecideProtection(bool? defenderEnabled, bool? defenderRealtime, int? defenderSigAge, IReadOnlyList<AvProduct>? products)
    {
        if (defenderEnabled == true) return (defenderRealtime, "Microsoft Defender", defenderSigAge);
        // Defender is passive or unreadable: only a product that Security Center reports as enabled counts as protection.
        var third = products?.Where(p => !p.Name.Contains("Defender", StringComparison.OrdinalIgnoreCase)).ToList();
        var on = third?.FirstOrDefault(p => p.Enabled == true);
        if (on is not null) return (true, on.Name, null);
        // Defender explicitly off and Security Center readable with nothing enabled => really unprotected.
        if (defenderEnabled == false && products is not null && (third!.Count == 0 || third.All(p => p.Enabled == false))) return (false, null, null);
        return (null, null, null);   // cannot be verified
    }

    public static readonly string[] StepNames = { "h.protection", "h.firewall", "h.secureboot", "h.disks", "h.volumes", "h.battery", "h.events", "h.reboot", "h.os", "h.startup", "h.licence" };

    public static HealthInputs Collect(Action<string>? onStep = null, ISet<string>? skip = null)
    {
        var h = new HealthInputs();
        int n = 0;
        void Try(Action a) { var name = StepNames[n++]; if (skip is not null && skip.Contains(name)) return; onStep?.Invoke(name); try { a(); } catch { } }
        Try(() =>
        {
            var d = Wmi.Query(@"root\Microsoft\Windows\Defender", "MSFT_MpComputerStatus")?.FirstOrDefault();
            int? age = null;
            var upd = d?.Date("AntivirusSignatureLastUpdated");
            if (upd is not null) age = Math.Max(0, (int)(DateTime.Now - upd.Value).TotalDays);
            var products = AntivirusProducts(out _);
            var (active, source, sig) = DecideProtection(d?.Flag("AntivirusEnabled"), d?.Flag("RealTimeProtectionEnabled"), age, products);
            h.ProtectionActive = active; h.ProtectionSource = source; h.SignatureAgeDays = sig;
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
            var physical = Inventory.PhysicalVolumeLetters();
            int? min = null;
            foreach (var v in vols)
            {
                // a cloud or virtual drive being "full" says nothing about this PC's disks
                if (physical is not null && !physical.Contains(v.Str("DeviceID") ?? "")) continue;
                var size = v.Num("Size"); var free = v.Num("FreeSpace");
                if (size is null or 0 || free is null) continue;
                var p = (int)Math.Round(free.Value * 100.0 / size.Value);
                if (min is null || p < min) min = p;
            }
            h.MinFreePercent = min;
        });
        Try(() =>
        {
            var b = Battery.Read();
            h.HasBattery = b.Presence switch { BatteryPresence.Present => true, BatteryPresence.Absent => false, _ => null };
            h.BatteryHealthPercent = b.WorstHealthPercent;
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
        Try(() => { var l = Licensing.Read(out _); if (l.LicenceStatus is int ls) h.WindowsActivated = ls == 1; });
        return h;
    }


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
