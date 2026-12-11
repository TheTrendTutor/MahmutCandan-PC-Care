using Microsoft.Win32;

namespace PcCare.Core;

/// <summary>Builds the "My computer" identity card. Everything here is read-only.</summary>
public static class Inventory
{
    const string Cim = @"root\cimv2";

    public static readonly string[] StepNames = { "computer", "board", "cpu", "gpu", "ram", "storage", "display", "network", "battery", "os", "security" };

    /// <param name="onStep">Told the name of each section just before it is read (the isolated worker reports it to its parent).</param>
    /// <param name="skip">Sections to leave out, e.g. because their provider hung repeatedly.</param>
    public static Snapshot Collect(CancellationToken ct = default, Action<string>? onStep = null, ISet<string>? skip = null)
    {
        var snap = new Snapshot();
        var steps = new Action<Snapshot>[] { Computer, Board, Cpu, Gpu, Ram, Storage, Display, Network, Battery, Os, Security };
        for (int i = 0; i < steps.Length; i++)
        {
            ct.ThrowIfCancellationRequested();   // between sections, so a cancelled or timed-out analysis stops promptly
            if (skip is not null && skip.Contains(StepNames[i])) continue;
            onStep?.Invoke(StepNames[i]);
            var step = steps[i];
            Safe(() => step(snap));
        }
        return snap;
    }

    static void Safe(Action a) { try { a(); } catch { /* one failing section must not hide the others */ } }

    static InfoSection Section(Snapshot s, string key)
    {
        var sec = new InfoSection(key, Loc.T("s." + key));
        s.Sections.Add(sec);
        return sec;
    }

    public static string? DeviceTypeFromChassis(IEnumerable<int> chassis, string? model)
    {
        if (model is not null && (model.Contains("Virtual", StringComparison.OrdinalIgnoreCase) || model.Contains("VMware", StringComparison.OrdinalIgnoreCase))) return Loc.T("t.vm");
        foreach (var c in chassis)
        {
            switch (c)
            {
                case 13: return Loc.T("t.aio");
                case 8: case 9: case 10: case 14: case 31: case 32: return Loc.T("t.laptop");
                case 30: return Loc.T("t.tablet");
                case 35: case 36: return Loc.T("t.mini");
                case 3: case 4: case 5: case 6: case 7: case 15: case 16: return Loc.T("t.desktop");
            }
        }
        return null;
    }

    static void Computer(Snapshot s)
    {
        var sec = Section(s, "computer");
        var cs = Wmi.Query(Cim, "Win32_ComputerSystem")?.FirstOrDefault();
        var enc = Wmi.Query(Cim, "Win32_SystemEnclosure")?.FirstOrDefault();
        var bios = Wmi.Query(Cim, "Win32_BIOS")?.FirstOrDefault();
        var maker = cs?.Str("Manufacturer");
        var model = cs?.Str("Model");
        var chassis = new List<int>();
        if (enc is not null && enc.TryGetValue("ChassisTypes", out var ct) && ct is Array arr)
            foreach (var x in arr) chassis.Add(Convert.ToInt32(x));
        s.DeviceType = DeviceTypeFromChassis(chassis, model);
        s.Model = string.Join(" ", new[] { maker, model }.Where(x => !string.IsNullOrWhiteSpace(x)));
        if (s.Model.Length == 0) s.Model = null;
        sec.Add(Loc.T("l.maker"), maker);
        sec.Add(Loc.T("l.model"), model);
        sec.Add(Loc.T("l.type"), s.DeviceType);
        sec.Add(Loc.T("l.serial"), bios?.Str("SerialNumber"), sensitive: true);
        sec.Add(Loc.T("l.name"), Environment.MachineName, sensitive: true);
        s.RamBytes = cs?.Num("TotalPhysicalMemory");
    }

    static void Board(Snapshot s)
    {
        var sec = Section(s, "board");
        var bb = Wmi.Query(Cim, "Win32_BaseBoard")?.FirstOrDefault();
        var bios = Wmi.Query(Cim, "Win32_BIOS")?.FirstOrDefault();
        var cs = Wmi.Query(Cim, "Win32_ComputerSystem")?.FirstOrDefault();
        var cpu = Wmi.Query(Cim, "Win32_Processor")?.FirstOrDefault();
        var board = string.Join(" ", new[] { bb?.Str("Manufacturer"), bb?.Str("Product"), bb?.Str("Version") }.Where(x => !IsPlaceholder(x)));
        sec.Add(Loc.T("l.board"), board);
        sec.Add(Loc.T("l.bios"), bios?.Str("SMBIOSBIOSVersion"));
        sec.Add(Loc.T("l.biosDate"), Fmt.Date(bios?.Date("ReleaseDate")));
        sec.Add(Loc.T("l.secureBoot"), Loc.OnOff(SecureBoot()));
        var tpm = TpmText(out var tpmState);
        sec.Add(Loc.T("l.tpm"), tpm, whenMissing: tpmState);
        sec.Add(Loc.T("l.virt"), VirtualizationText(cpu?.Flag("VirtualizationFirmwareEnabled"), cs?.Flag("HypervisorPresent")));
        sec.Add(Loc.T("l.hypervisor"), Loc.YesNo(cs?.Flag("HypervisorPresent")));
    }

    /// <summary>Texts that firmware vendors leave in fields they did not fill in.</summary>
    public static bool IsPlaceholder(string? v) =>
        string.IsNullOrWhiteSpace(v) || v.Trim().ToLowerInvariant() is "not applicable" or "to be filled by o.e.m." or "default string" or "none" or "n/a" or "system product name" or "system version" or "not specified" or "unknown";

    /// <summary>While a hypervisor runs, Windows reports firmware virtualisation as "off" because the hypervisor owns it.
    /// A running hypervisor proves it is on.</summary>
    public static string? VirtualizationText(bool? firmwareFlag, bool? hypervisor) =>
        hypervisor == true ? Loc.T("virt.inUse") : Loc.YesNo(firmwareFlag);

    /// <summary>Drive letters that live on a real partition. Cloud and virtual drives (Google Drive, mounted images) have none.
    /// Null when that could not be determined.</summary>
    public static HashSet<string>? PhysicalVolumeLetters()
    {
        var links = Wmi.Query(Cim, "Win32_LogicalDiskToPartition");
        if (links is null || links.Count == 0) return null;
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in links) if (LetterFromReference(l.Str("Dependent")) is { } letter) set.Add(letter);
        return set.Count == 0 ? null : set;
    }

    public static string? LetterFromReference(string? reference)
    {
        if (reference is null) return null;
        var m = System.Text.RegularExpressions.Regex.Match(reference, "DeviceID=\"?([A-Za-z]:)\"?");
        return m.Success ? m.Groups[1].Value.ToUpperInvariant() : null;
    }

    public static bool? SecureBoot()
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State");
            var v = k?.GetValue("UEFISecureBootEnabled");
            return v is null ? null : Convert.ToInt32(v) == 1;
        }
        catch { return null; }
    }

    /// <summary>TPM details need administrator rights; without them the answer is Unknown, not "absent".</summary>
    public static bool? TpmPresent()
    {
        var rows = Wmi.Query(@"root\cimv2\Security\MicrosoftTpm", "Win32_Tpm");
        if (rows is null) return null;
        return rows.Count > 0;
    }

    public static string? TpmText(out InfoState state)
    {
        var rows = Wmi.Query(@"root\cimv2\Security\MicrosoftTpm", "Win32_Tpm", null, out var st);
        state = st.ToInfoState();
        if (rows is null) return null;
        if (rows.Count == 0) return Loc.T("no");
        var spec = rows[0].Str("SpecVersion");
        var ver = spec?.Split(',')[0].Trim();
        return ver is null ? Loc.T("yes") : "TPM " + ver;
    }

    static void Cpu(Snapshot s)
    {
        var sec = Section(s, "cpu");
        var cpu = Wmi.Query(Cim, "Win32_Processor")?.FirstOrDefault();
        s.Cpu = cpu?.Str("Name");
        sec.Add(Loc.T("l.model"), s.Cpu);
        sec.Add(Loc.T("l.maker"), cpu?.Str("Manufacturer"));
        var cores = cpu?.Num("NumberOfCores");
        var logical = cpu?.Num("NumberOfLogicalProcessors");
        sec.Add(Loc.T("l.cores"), cores is null || logical is null ? null : $"{cores} / {logical}");
        var mhz = cpu?.Num("MaxClockSpeed");
        sec.Add(Loc.T("l.clock"), mhz is null ? null : (mhz.Value / 1000.0).ToString("0.00") + " GHz");
        var l2 = cpu?.Num("L2CacheSize"); var l3 = cpu?.Num("L3CacheSize");
        sec.Add(Loc.T("l.cache"), l2 is null && l3 is null ? null : $"{Kb(l2)} / {Kb(l3)}");
        sec.Add(Loc.T("l.arch"), cpu?.Num("Architecture") switch { 9UL => "x64", 12UL => "ARM64", 0UL => "x86", 5UL => "ARM", _ => null });
        sec.Add(Loc.T("l.socket"), cpu?.Str("SocketDesignation"));
    }

    static string Kb(ulong? kb) => kb is null or 0 ? Loc.T("unknown") : (kb.Value >= 1024 ? (kb.Value / 1024.0).ToString("0.#") + " MB" : kb + " KB");

    static void Gpu(Snapshot s)
    {
        var sec = Section(s, "gpu");
        var rows = Wmi.Query(Cim, "Win32_VideoController");
        if (rows is null) { sec.Add(Loc.T("l.model"), null); return; }
        var dxgi = Dxgi.Adapters();
        foreach (var g in rows)
        {
            var name = g.Str("Name");
            if (name is not null) s.Gpus.Add(name);
            sec.Add(Loc.T("l.model"), name);
            var dx = dxgi is null ? null : Dxgi.Match(dxgi, g.Str("PNPDeviceID"), name);
            if (dx is not null)
            {
                // DirectX figures: 64-bit, and dedicated memory is kept apart from memory borrowed from system RAM.
                sec.Add(Loc.T("l.vramDedicated"), dx.DedicatedVideoMemory == 0 ? Loc.T("gpu.noDedicated") : Fmt.Bytes(dx.DedicatedVideoMemory) + " (DXGI)");
                sec.Add(Loc.T("l.vramShared"), Fmt.Bytes(dx.SharedSystemMemory) + " (DXGI)");
            }
            else
            {
                var reg = VideoMemory(name, g.Str("PNPDeviceID"), g.Num("AdapterRAM"));
                sec.Add(Loc.T("l.vram"), reg is null ? null : Fmt.Bytes(reg) + " (" + Loc.T("gpu.lowConfidence") + ")");
            }
            sec.Add(Loc.T("l.driver"), g.Str("DriverVersion"));
            sec.Add(Loc.T("l.driverDate"), Fmt.Date(g.Date("DriverDate")));
            var w = g.Num("CurrentHorizontalResolution"); var h = g.Num("CurrentVerticalResolution"); var hz = g.Num("CurrentRefreshRate");
            if (w is not null && h is not null) sec.Add(Loc.T("l.resolution"), $"{w} x {h}" + (hz is null ? "" : $" @ {hz} Hz"));
        }
    }

    /// <summary>Win32_VideoController.AdapterRAM is a 32-bit field and wrong above 4 GB; the registry has the 64-bit value.</summary>
    static ulong? VideoMemory(string? name, string? pnpId, ulong? wmiValue)
    {
        try
        {
            using var cls = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
            if (cls is not null && (name is not null || pnpId is not null))
            {
                foreach (var sub in cls.GetSubKeyNames())
                {
                    if (sub.Length != 4) continue;
                    using var k = cls.OpenSubKey(sub);
                    if (k is null) continue;
                    // Prefer the hardware id (two different GPUs can share a driver description); fall back to the name.
                    var match = Convert.ToString(k.GetValue("MatchingDeviceId"));
                    bool byId = !string.IsNullOrEmpty(match) && pnpId is not null && pnpId.StartsWith(match, StringComparison.OrdinalIgnoreCase);
                    bool byName = string.Equals(Convert.ToString(k.GetValue("DriverDesc")), name, StringComparison.OrdinalIgnoreCase);
                    if (!byId && !(byName && (string.IsNullOrEmpty(match) || pnpId is null))) continue;
                    var q = k.GetValue("HardwareInformation.qwMemorySize");
                    if (q is long l && l > 0) return (ulong)l;
                    if (q is byte[] b && b.Length >= 8) return BitConverter.ToUInt64(b, 0);
                }
            }
        }
        catch { }
        // 4 GB or just below it in a 32-bit field means "at least 4 GB": that is not a measurement.
        if (wmiValue is null || wmiValue.Value >= 0xFFF00000UL) return null;
        return wmiValue;
    }

    static void Ram(Snapshot s)
    {
        var sec = Section(s, "ram");
        var mods = Wmi.Query(Cim, "Win32_PhysicalMemory");
        var arr = Wmi.Query(Cim, "Win32_PhysicalMemoryArray")?.FirstOrDefault();
        sec.Add(Loc.T("l.total"), Fmt.Bytes(s.RamBytes));
        var slots = arr?.Num("MemoryDevices");
        sec.Add(Loc.T("l.slots"), mods is null || slots is null ? null : $"{mods.Count} / {slots}");
        var maxKb = arr?.Num("MaxCapacityEx") ?? arr?.Num("MaxCapacity");
        sec.Add(Loc.T("l.maxRam"), maxKb is null or 0 ? null : Fmt.Bytes(maxKb.Value * 1024));
        if (mods is null) return;
        foreach (var m in mods)
        {
            var type = m.Num("SMBIOSMemoryType") switch { 20UL => "DDR", 21UL => "DDR2", 24UL => "DDR3", 26UL => "DDR4", 34UL => "DDR5", 30UL => "LPDDR4", 35UL => "LPDDR5", _ => null };
            var speed = m.Num("ConfiguredClockSpeed") ?? m.Num("Speed");
            var parts = new[] { Fmt.Bytes(m.Num("Capacity")), type, speed is null or 0 ? null : speed + " MHz", m.Str("Manufacturer"), m.Str("PartNumber") };
            sec.Add($"{Loc.T("l.module")} {m.Str("DeviceLocator")}".Trim(), string.Join(" · ", parts.Where(x => !string.IsNullOrWhiteSpace(x))));
        }
    }

    public sealed record DiskInfo(string? Name, string? Media, ulong? Size, int? Health, string? Bus, string? Firmware, int? TempC, int? WearPercent, ulong? PowerOnHours, InfoState DetailState = InfoState.Unknown);

    public static List<DiskInfo>? PhysicalDisks()
    {
        const string ns = @"root\Microsoft\Windows\Storage";
        var disks = Wmi.Query(ns, "MSFT_PhysicalDisk");
        if (disks is null) return null;
        var rel = Wmi.Query(ns, "MSFT_StorageReliabilityCounter", null, out var relStatus);   // needs administrator
        var detail = rel is null ? relStatus.ToInfoState() : InfoState.Unknown;
        var list = new List<DiskInfo>();
        foreach (var d in disks)
        {
            var id = d.Str("DeviceId");
            var r = rel?.FirstOrDefault(x => x.Str("DeviceId") == id);
            var media = d.Num("MediaType") switch { 3UL => "HDD", 4UL => "SSD", 5UL => "SCM", _ => null };
            var bus = d.Num("BusType") switch { 17UL => "NVMe", 11UL => "SATA", 7UL => "USB", 10UL => "SAS", 8UL => "RAID", 12UL => "SD", 15UL => "Virtual", _ => null };
            int? temp = r?.Num("Temperature") is ulong t && t > 0 && t < 120 ? (int)t : null;
            int? wear = r?.Num("Wear") is ulong w && w <= 100 ? (int)w : null;
            list.Add(new DiskInfo(d.Str("FriendlyName"), media, d.Num("Size"), d.Num("HealthStatus") is ulong h ? (int)h : null, bus, d.Str("FirmwareVersion"), temp, wear, r?.Num("PowerOnHours"), detail));
        }
        return list;
    }

    static void Storage(Snapshot s)
    {
        var sec = Section(s, "storage");
        var disks = PhysicalDisks();
        if (disks is null) sec.Add(Loc.T("l.model"), null);
        else
        {
            ulong total = 0;
            foreach (var d in disks)
            {
                if (d.Size is not null) total += d.Size.Value;
                sec.Add(Loc.T("l.model"), string.Join(" · ", new[] { d.Name, d.Media, d.Bus, Fmt.Bytes(d.Size) }.Where(x => !string.IsNullOrWhiteSpace(x))));
                sec.Add(Loc.T("l.health"), d.Health switch { 0 => Loc.T("h.healthy"), 1 => Loc.T("h.warning"), 2 => Loc.T("h.unhealthy"), _ => null });
                sec.Add(Loc.T("l.firmware"), d.Firmware);
                sec.Add(Loc.T("l.temp"), d.TempC is null ? null : d.TempC + " °C", whenMissing: d.DetailState);
                sec.Add(Loc.T("l.wear"), d.WearPercent is null ? null : "%" + d.WearPercent, whenMissing: d.DetailState);
                sec.Add(Loc.T("l.hours"), d.PowerOnHours?.ToString(), whenMissing: d.DetailState);
            }
            if (total > 0) s.StorageBytes = total;
        }
        var vols = Wmi.Query(Cim, "Win32_LogicalDisk", "DriveType=3");
        if (vols is null) return;
        foreach (var v in vols)
        {
            var size = v.Num("Size"); var free = v.Num("FreeSpace");
            if (size is null or 0) continue;
            sec.Add($"{Loc.T("l.volume")} {v.Str("DeviceID")}", $"{Fmt.Bytes(free)} {Loc.T("l.free")} / {Fmt.Bytes(size)} · {v.Str("FileSystem")}");
        }
    }

    static void Display(Snapshot s)
    {
        var rows = Wmi.Query(@"root\wmi", "WmiMonitorID");
        if (rows is null || rows.Count == 0) return;
        var sec = Section(s, "display");
        foreach (var m in rows)
            sec.Add(Loc.T("l.monitor"), string.Join(" ", new[] { m.Chars("ManufacturerName"), m.Chars("UserFriendlyName") }.Where(x => !string.IsNullOrWhiteSpace(x))));
    }

    static void Network(Snapshot s)
    {
        var rows = Wmi.Query(Cim, "Win32_NetworkAdapter", "PhysicalAdapter=TRUE");
        if (rows is null || rows.Count == 0) return;
        var sec = Section(s, "network");
        foreach (var n in rows)
        {
            sec.Add(Loc.T("l.model"), n.Str("Name"));
            sec.Add(Loc.T("l.mac"), n.Str("MACAddress"), sensitive: true);
            var sp = n.Num("Speed");
            if (n.Num("NetConnectionStatus") == 2 && sp is not null && sp.Value < 100_000_000_000UL)
                sec.Add(Loc.T("l.speed"), sp.Value >= 1_000_000_000 ? (sp.Value / 1e9).ToString("0.#") + " Gbps" : (sp.Value / 1e6).ToString("0") + " Mbps");
        }
    }

    static void Battery(Snapshot s)
    {
        var bat = PcCare.Core.Battery.Read();
        s.HasBattery = bat.Presence == BatteryPresence.Present;
        if (bat.Presence == BatteryPresence.Absent) return;   // desktops: no battery section at all
        var sec = Section(s, "battery");
        if (bat.Presence == BatteryPresence.Unknown) { sec.Add(Loc.T("s.battery"), null); return; }
        PcCare.Core.Battery.AddItems(sec, bat);
    }

    /// <summary>Why Windows may want a restart. Each indicator is true/false, or null when it could not be read.
    /// Nothing here is ever changed or deleted; the registry is only read.</summary>
    public sealed record RebootIndicators(bool? WindowsUpdate, bool? Servicing, bool? Installer, bool? FileOperations);

    public enum RebootNeed { WindowsUpdate, Installation, FileOperationsOnly, None, Unknown }

    /// <summary>One answer from the indicators. Pending file operations alone are not a restart requirement:
    /// ordinary program updates leave them behind all the time.</summary>
    public static RebootNeed Classify(RebootIndicators r)
    {
        if (r.WindowsUpdate == true || r.Servicing == true) return RebootNeed.WindowsUpdate;
        if (r.Installer == true) return RebootNeed.Installation;
        if (r.WindowsUpdate is null && r.Servicing is null && r.Installer is null) return RebootNeed.Unknown;
        if (r.FileOperations == true) return RebootNeed.FileOperationsOnly;
        return RebootNeed.None;
    }

    public static string RebootText(RebootNeed n) => Loc.T("reboot." + n);

    public static RebootIndicators ReadRebootIndicators()
    {
        static bool? Exists(string path) { try { using var probe = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion"); if (probe is null) return null; using var k = Registry.LocalMachine.OpenSubKey(path); return k is not null; } catch { return null; } }
        bool? installer = null, files = null;
        try { using var c = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Updates"); installer = c?.GetValue("UpdateExeVolatile") is object v && Convert.ToInt32(v) != 0; } catch { }
        try
        {
            using var sm = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager");
            if (sm is not null) files = sm.GetValue("PendingFileRenameOperations") is string[] { Length: > 0 } list && list.Any(x => !string.IsNullOrWhiteSpace(x));
        }
        catch { }
        return new RebootIndicators(
            Exists(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired"),
            Exists(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending"),
            installer, files);
    }

    /// <summary>True when Windows Update, servicing or an installer asks for a restart; false when none does;
    /// null when that could not be determined. Pending file operations alone do not count.</summary>
    public static bool? PendingReboot() => Classify(ReadRebootIndicators()) switch
    {
        RebootNeed.WindowsUpdate or RebootNeed.Installation => true,
        RebootNeed.Unknown => null,
        _ => false
    };

    static void Os(Snapshot s)
    {
        var sec = Section(s, "os");
        var os = Wmi.Query(Cim, "Win32_OperatingSystem")?.FirstOrDefault();
        string? display = null;
        try { using var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"); display = Convert.ToString(k?.GetValue("DisplayVersion")); } catch { }
        s.Os = os?.Str("Caption");
        sec.Add(Loc.T("l.edition"), s.Os);
        sec.Add(Loc.T("l.version"), string.IsNullOrWhiteSpace(display) ? os?.Str("Version") : $"{display} ({os?.Str("Version")})");
        sec.Add(Loc.T("l.build"), os?.Str("BuildNumber"));
        sec.Add(Loc.T("l.arch"), os?.Str("OSArchitecture"));
        sec.Add(Loc.T("l.installed"), Fmt.Date(os?.Date("InstallDate")));
        var boot = os?.Date("LastBootUpTime");
        sec.Add(Loc.T("l.boot"), Fmt.DateTimeText(boot));
        if (boot is not null) { var up = DateTime.Now - boot.Value; sec.Add(Loc.T("l.uptime"), $"{(int)up.TotalDays} {Loc.T("d.days")} {up.Hours} {Loc.T("d.hours")}"); }
        sec.Add(Loc.T("l.pendingReboot"), RebootText(Classify(ReadRebootIndicators())));
    }

    static void Security(Snapshot s)
    {
        var sec = Section(s, "security");
        foreach (var i in Modules.SecurityItems()) sec.Items.Add(i);
    }
}
