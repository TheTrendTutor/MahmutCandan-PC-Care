using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Win32;

namespace PcCare.Core;

/// <summary>Read-only data for the module pages (security, energy, storage, network).</summary>
public static class Modules
{
    static InfoItem Item(string label, string? value, bool sensitive = false, InfoState missing = InfoState.Unknown)
    {
        var v = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        return new InfoItem(label, v, sensitive, v is null ? missing : InfoState.Known);
    }

    static int? RegDword(RegistryKey root, string path, string name)
    {
        try { using var k = root.OpenSubKey(path); var v = k?.GetValue(name); return v is null ? null : Convert.ToInt32(v); }
        catch { return null; }
    }

    public static List<InfoItem> SecurityItems()
    {
        var list = new List<InfoItem>();
        // Defender: "off", "replaced by another antivirus" and "could not be read" are three different answers.
        var def = Wmi.Query(@"root\Microsoft\Windows\Defender", "MSFT_MpComputerStatus", null, out var defStatus)?.FirstOrDefault();
        var av = HealthCollector.AntivirusProducts(out var avStatus);
        int? sigAge = def?.Date("AntivirusSignatureLastUpdated") is DateTime upd ? Math.Max(0, (int)(DateTime.Now - upd).TotalDays) : null;
        var (active, source, _) = HealthCollector.DecideProtection(def?.Flag("AntivirusEnabled"), def?.Flag("RealTimeProtectionEnabled"), sigAge, av);
        // One explicit line: is anything protecting this PC, and who says so.
        list.Add(Item(Loc.T("l.protection"), active is null ? null : (active.Value ? $"{Loc.T("on")} · {source}" : Loc.T("off")), missing: defStatus == WmiStatus.AccessDenied ? InfoState.AccessDenied : InfoState.Unknown));
        if (def is null) list.Add(Item(Loc.T("l.defender"), null, missing: defStatus.ToInfoState()));
        else if (def.Flag("AntivirusEnabled") == true)
        {
            list.Add(Item(Loc.T("l.defender"), Loc.OnOff(def.Flag("RealTimeProtectionEnabled"))));
            list.Add(Item(Loc.T("l.sig"), sigAge is null ? null : $"{sigAge} {Loc.T("d.daysOld")}"));
        }
        else list.Add(Item(Loc.T("l.defender"), Loc.T("sec.defPassive")));
        if (av is not null) list.Add(Item(Loc.T("l.avProducts"), av.Count == 0 ? Loc.T("none") : string.Join(", ", av.Select(p => p.Name + " (" + (p.Enabled is null ? Loc.T("unknown") : Loc.OnOff(p.Enabled)) + ")"))));
        else if (avStatus != WmiStatus.NotFound) list.Add(Item(Loc.T("l.avProducts"), null, missing: avStatus.ToInfoState()));

        var fw = Wmi.Query(@"root\StandardCimv2", "MSFT_NetFirewallProfile", null, out var fwStatus);
        if (fw is null || fw.Count == 0) list.Add(Item(Loc.T("l.firewall"), null, missing: fwStatus.ToInfoState()));
        else foreach (var p in fw) list.Add(Item($"{Loc.T("l.firewall")} ({p.Str("Name")})", Loc.OnOff(p.Num("Enabled") is ulong e ? e == 1 : null)));

        list.Add(Item(Loc.T("l.secureBoot"), Inventory.SecureBoot() is bool sb ? Loc.OnOff(sb) : null));
        var tpm = Inventory.TpmText(out var tpmState);
        list.Add(Item(Loc.T("l.tpm"), tpm, missing: tpmState));
        var uac = RegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "EnableLUA");
        list.Add(Item(Loc.T("l.uac"), uac is null ? null : Loc.OnOff(uac == 1)));
        var rdpDeny = RegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Terminal Server", "fDenyTSConnections");
        list.Add(Item(Loc.T("l.rdp"), rdpDeny is null ? null : (rdpDeny == 0 ? Loc.T("sec.rdpOn") : Loc.T("sec.rdpOff"))));
        list.Add(Item(Loc.T("l.bitlocker"), BitLockerText(out var blState), missing: blState));
        return list;
    }

    /// <summary>BitLocker state of the system drive. Needs administrator rights; otherwise reported as such.</summary>
    public static string? BitLockerText(out InfoState state)
    {
        var sys = Environment.GetEnvironmentVariable("SystemDrive") ?? "C:";
        var rows = Wmi.Query(@"root\cimv2\Security\MicrosoftVolumeEncryption", "Win32_EncryptableVolume", null, out var st);
        state = st.ToInfoState();
        if (rows is null) return null;
        var v = rows.FirstOrDefault(r => string.Equals(r.Str("DriveLetter"), sys, StringComparison.OrdinalIgnoreCase));
        if (v is null) { state = InfoState.Unknown; return null; }
        return v.Num("ProtectionStatus") switch { 1UL => Loc.T("on"), 0UL => Loc.T("sec.blOff"), _ => null };
    }

    public static List<InfoSection> SecuritySections()
    {
        var sec = new InfoSection("security", Loc.T("s.security"));
        sec.Items.AddRange(SecurityItems());
        var stab = new InfoSection("stability", Loc.T("score.stability"));
        var n = HealthCollector.CountKernelPower41(14);
        stab.Add(Loc.T("l.shutdowns"), n?.ToString());
        stab.Add(Loc.T("l.pendingReboot"), Inventory.RebootText(Inventory.Classify(Inventory.ReadRebootIndicators())));
        stab.Add(Loc.T("l.note"), Loc.T("sec.kpNote"));
        return new List<InfoSection> { sec, Licensing.Section(out _), stab };
    }

    [System.Runtime.InteropServices.DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr schemeGuid);
    [System.Runtime.InteropServices.DllImport("powrprof.dll")] static extern uint PowerReadFriendlyName(IntPtr root, ref Guid scheme, IntPtr sub, IntPtr setting, byte[]? buffer, ref uint size);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr mem);

    /// <summary>Name of the active power plan. Asked from the power API first (works without administrator rights),
    /// then from WMI (which needs them on current Windows).</summary>
    public static string? ActivePowerPlan(out InfoState state)
    {
        state = InfoState.Unknown;
        try
        {
            if (PowerGetActiveScheme(IntPtr.Zero, out var ptr) == 0 && ptr != IntPtr.Zero)
            {
                try
                {
                    var guid = System.Runtime.InteropServices.Marshal.PtrToStructure<Guid>(ptr);
                    uint size = 0;
                    PowerReadFriendlyName(IntPtr.Zero, ref guid, IntPtr.Zero, IntPtr.Zero, null, ref size);
                    if (size is > 2 and < 4096)
                    {
                        var buf = new byte[size];
                        if (PowerReadFriendlyName(IntPtr.Zero, ref guid, IntPtr.Zero, IntPtr.Zero, buf, ref size) == 0)
                        {
                            var name = System.Text.Encoding.Unicode.GetString(buf, 0, (int)size).TrimEnd('\0').Trim();
                            if (name.Length > 0) return name;
                        }
                    }
                }
                finally { LocalFree(ptr); }
            }
        }
        catch { }
        var rows = Wmi.Query(@"root\cimv2\power", "Win32_PowerPlan", "IsActive=TRUE", out var st);
        state = st.ToInfoState();
        return rows?.FirstOrDefault()?.Str("ElementName");
    }

    /// <summary>Battery page on laptops; on desktops and All-in-Ones it becomes an energy page without battery rows.</summary>
    public static List<InfoSection> EnergySections()
    {
        var list = new List<InfoSection>();
        var power = Power.Read();
        var bat = Battery.Read();
        var gen = new InfoSection("power", Loc.T("s.power"));
        gen.Add(Loc.T("l.powerSource"), power.Source switch { PowerSource.Ac => Loc.T("p.ac"), PowerSource.Battery => Loc.T("p.battery"), _ => null });
        var plan = ActivePowerPlan(out var planState);
        gen.Add(Loc.T("l.powerPlan"), plan, whenMissing: planState);
        gen.Add(Loc.T("s.battery"), bat.Presence switch { BatteryPresence.Present => Loc.T("yes"), BatteryPresence.Absent => Loc.T("p.nobattery"), _ => null });
        list.Add(gen);
        if (bat.Presence == BatteryPresence.Present)
        {
            var b = new InfoSection("battery", Loc.T("s.battery"));
            Battery.AddItems(b, bat);
            b.Add(Loc.T("l.note"), Loc.T("p.estimate"));
            list.Add(b);
        }
        return list;
    }

    public static List<InfoSection> StorageSections()
    {
        var list = new List<InfoSection>();
        var disks = Inventory.PhysicalDisks();
        if (disks is null) { var e = new InfoSection("storage", Loc.T("s.storage")); e.Add(Loc.T("l.model"), null); list.Add(e); }
        else
        {
            int n = 0;
            foreach (var d in disks)
            {
                var sec = new InfoSection("disk" + n++, d.Name ?? Loc.T("s.storage"));
                sec.Add(Loc.T("l.type"), string.Join(" · ", new[] { d.Media, d.Bus }.Where(x => !string.IsNullOrWhiteSpace(x))));
                sec.Add(Loc.T("l.total"), Fmt.Bytes(d.Size));
                sec.Add(Loc.T("l.health"), d.Health switch { 0 => Loc.T("h.healthy"), 1 => Loc.T("h.warning"), 2 => Loc.T("h.unhealthy"), _ => null });
                sec.Add(Loc.T("l.firmware"), d.Firmware);
                sec.Add(Loc.T("l.temp"), d.TempC is null ? null : d.TempC + " °C", whenMissing: d.DetailState);
                sec.Add(Loc.T("l.wear"), d.WearPercent is null ? null : "%" + d.WearPercent, whenMissing: d.DetailState);
                sec.Add(Loc.T("l.hours"), d.PowerOnHours?.ToString(), whenMissing: d.DetailState);
                list.Add(sec);
            }
        }
        var vols = Wmi.Query(@"root\cimv2", "Win32_LogicalDisk", "DriveType=3");
        var physical = Inventory.PhysicalVolumeLetters();
        var vsec = new InfoSection("volumes", Loc.T("s.volumes"));
        if (vols is null) vsec.Add(Loc.T("l.volume"), null);
        else foreach (var v in vols)
        {
            var size = v.Num("Size"); var free = v.Num("FreeSpace");
            if (size is null or 0 || free is null) continue;
            int pct = (int)Math.Round(free.Value * 100.0 / size.Value);
            vsec.Add($"{Loc.T("l.volume")} {v.Str("DeviceID")} {v.Str("VolumeName")}".Trim(), $"{Fmt.Bytes(free)} {Loc.T("l.free")} / {Fmt.Bytes(size)} (%{pct}) · {v.Str("FileSystem")}" + (physical is not null && !physical.Contains(v.Str("DeviceID") ?? "") ? " · " + Loc.T("vol.virtual") : ""));
        }
        vsec.Add(Loc.T("l.bitlocker"), BitLockerText(out var bl), whenMissing: bl);
        list.Add(vsec);
        return list;
    }

    /// <summary>True for adapters that only tunnel or virtualise traffic already counted on a physical adapter.</summary>
    public static bool IsVirtualAdapter(string? name, string? description)
    {
        var text = (name + " " + description).ToLowerInvariant();
        string[] marks = { "virtual", "hyper-v", "vmware", "virtualbox", "vethernet", "loopback", "tap-", "tap ", "tunnel", "wireguard", "wintun", "vpn", "wan miniport", "bluetooth", "teredo", "isatap", "npcap", "cloudflare", "tailscale", "zerotier", "pseudo" };
        return marks.Any(m => text.Contains(m));
    }

    public static List<InfoSection> NetworkSections()
    {
        var list = new List<InfoSection>();
        NetworkInterface[] nics;
        try { nics = NetworkInterface.GetAllNetworkInterfaces(); }
        catch { var e = new InfoSection("network", Loc.T("s.network")); e.Add(Loc.T("l.model"), null); return new List<InfoSection> { e }; }
        int n = 0;
        foreach (var nic in nics.OrderByDescending(x => x.OperationalStatus == OperationalStatus.Up))
        {
            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
            bool up = nic.OperationalStatus == OperationalStatus.Up;
            if (!up && IsVirtualAdapter(nic.Name, nic.Description)) continue;
            var sec = new InfoSection("nic" + n++, nic.Name);
            sec.Add(Loc.T("l.model"), nic.Description);
            sec.Add(Loc.T("l.type"), nic.NetworkInterfaceType switch { NetworkInterfaceType.Wireless80211 => "Wi-Fi", NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet => "Ethernet", var t => t.ToString() }
                + (IsVirtualAdapter(nic.Name, nic.Description) ? $" ({Loc.T("net.virtual")})" : ""));
            sec.Add(Loc.T("l.batStatus"), up ? Loc.T("net.up") : Loc.T("net.down"));
            if (up)
            {
                if (nic.Speed > 0 && nic.Speed < 100_000_000_000) sec.Add(Loc.T("l.speed"), nic.Speed >= 1_000_000_000 ? (nic.Speed / 1e9).ToString("0.#") + " Gbps" : (nic.Speed / 1e6).ToString("0") + " Mbps");
                try
                {
                    var ip = nic.GetIPProperties();
                    sec.Add(Loc.T("l.ip"), string.Join(", ", ip.UnicastAddresses.Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork).Select(a => a.Address.ToString())), sensitive: true);
                    sec.Add(Loc.T("l.gateway"), string.Join(", ", ip.GatewayAddresses.Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork).Select(a => a.Address.ToString())), sensitive: true);
                    sec.Add("DNS", string.Join(", ", ip.DnsAddresses.Where(a => a.AddressFamily == AddressFamily.InterNetwork).Select(a => a.ToString())), sensitive: true);
                }
                catch { sec.Add(Loc.T("l.ip"), null); }
            }
            var mac = nic.GetPhysicalAddress().ToString();
            sec.Add(Loc.T("l.mac"), mac.Length == 12 ? string.Join(":", Enumerable.Range(0, 6).Select(i => mac.Substring(i * 2, 2))) : null, sensitive: true);
            list.Add(sec);
        }
        var px = new InfoSection("proxy", Loc.T("s.proxy"));
        var en = RegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Internet Settings", "ProxyEnable");
        px.Add(Loc.T("s.proxy"), en is null ? null : Loc.OnOff(en == 1));
        if (en == 1) { try { using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings"); px.Add(Loc.T("l.proxyServer"), Convert.ToString(k?.GetValue("ProxyServer")), sensitive: true); } catch { } }
        list.Add(px);
        return list;
    }
}
