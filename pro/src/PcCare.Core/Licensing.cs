using System.Runtime.InteropServices;

namespace PcCare.Core;

/// <summary>What Windows itself says about its licence ("genuine" check of the Software Licensing service).</summary>
public enum GenuineState { Genuine, InvalidLicense, Tampered, Offline, Unknown }
public enum LicenceChannel { OemDigital, OemSlp, OemCoa, Retail, VolumeKmsClient, VolumeKmsHost, VolumeMak, Other, Unknown }
public enum LicenceVerdict { Genuine, GenuineVolume, NotActivated, Grace, NotGenuine, Unknown }

/// <summary>The activation facts of this Windows installation. Never holds the full product key.</summary>
public sealed record WindowsLicence(int? LicenceStatus, string? Description, string? KeyLast5, long? GraceMinutes, GenuineState Genuine, bool? OemKeyInFirmware, string? KmsHost, string? ProductName);

/// <summary>Reads whether Windows is activated and through which channel. Read-only: nothing is activated, changed or bypassed.</summary>
public static class Licensing
{
    [DllImport("slc.dll")] static extern int SLIsGenuineLocal(ref Guid appId, out int state, IntPtr uiOptions);
    const string WindowsAppId = "55c92734-d682-4d71-983e-d6ec3f16059f";

    public static GenuineState AskWindows()
    {
        try
        {
            var id = new Guid(WindowsAppId);
            if (SLIsGenuineLocal(ref id, out int state, IntPtr.Zero) != 0) return GenuineState.Unknown;
            return state switch { 0 => GenuineState.Genuine, 1 => GenuineState.InvalidLicense, 2 => GenuineState.Tampered, 3 => GenuineState.Offline, _ => GenuineState.Unknown };
        }
        catch { return GenuineState.Unknown; }
    }

    /// <summary>The licence channel is part of Windows' own description of the installed key (e.g. "Windows(R) Operating System, OEM_DM channel").</summary>
    public static LicenceChannel Channel(string? description)
    {
        if (string.IsNullOrWhiteSpace(description)) return LicenceChannel.Unknown;
        var d = description.ToUpperInvariant();
        if (d.Contains("OEM_DM")) return LicenceChannel.OemDigital;
        if (d.Contains("OEM_SLP")) return LicenceChannel.OemSlp;
        if (d.Contains("OEM_COA")) return LicenceChannel.OemCoa;
        if (d.Contains("KMSCLIENT")) return LicenceChannel.VolumeKmsClient;
        if (d.Contains("VOLUME_KMS")) return LicenceChannel.VolumeKmsHost;
        if (d.Contains("VOLUME_MAK")) return LicenceChannel.VolumeMak;
        if (d.Contains("RETAIL")) return LicenceChannel.Retail;
        return LicenceChannel.Other;
    }

    /// <summary>One verdict from the facts. Pure. Windows' own "tampered / invalid" answer always wins over "activated".</summary>
    public static LicenceVerdict Assess(WindowsLicence l)
    {
        if (l.Genuine is GenuineState.Tampered or GenuineState.InvalidLicense) return LicenceVerdict.NotGenuine;
        switch (l.LicenceStatus)
        {
            case null: return l.Genuine == GenuineState.Genuine ? LicenceVerdict.Genuine : LicenceVerdict.Unknown;
            case 1:
                if (l.Genuine is GenuineState.Unknown or GenuineState.Offline) return LicenceVerdict.Unknown;   // activated, but Windows did not confirm "genuine"
                return Channel(l.Description) is LicenceChannel.VolumeKmsClient or LicenceChannel.VolumeKmsHost or LicenceChannel.VolumeMak ? LicenceVerdict.GenuineVolume : LicenceVerdict.Genuine;
            case 0 or 5: return LicenceVerdict.NotActivated;
            case 4: return LicenceVerdict.NotGenuine;          // "non-genuine grace"
            default: return LicenceVerdict.Grace;              // 2, 3, 6: grace periods
        }
    }

    /// <summary>A KMS server that is this very PC is not how organisations activate Windows.</summary>
    public static bool IsLoopbackHost(string? host) =>
        host is not null && (host.StartsWith("127.") || host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host == "::1" || host == "0.0.0.0"
                             || host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase));

    static readonly object CacheGate = new();
    static (WindowsLicence licence, InfoState state, DateTime at)? _cache;
    public static readonly TimeSpan CacheFor = TimeSpan.FromMinutes(10);

    /// <summary>The licence query is slow (seconds) and its answer does not change from minute to minute, so it is asked at most every ten minutes.</summary>
    public static WindowsLicence Read(out InfoState state)
    {
        lock (CacheGate)
        {
            if (_cache is { } c && DateTime.UtcNow - c.at < CacheFor) { state = c.state; return c.licence; }
            var fresh = ReadNow(out state);
            if (fresh.LicenceStatus is not null) _cache = (fresh, state, DateTime.UtcNow);   // failures are not cached
            return fresh;
        }
    }

    static WindowsLicence ReadNow(out InfoState state)
    {
        var rows = Wmi.Query(@"root\cimv2", "SoftwareLicensingProduct", $"ApplicationID='{WindowsAppId}' AND PartialProductKey IS NOT NULL", out var st, 45);
        state = st.ToInfoState();
        var p = rows?.OrderByDescending(r => r.Num("LicenseStatus") == 1UL).FirstOrDefault();
        var svc = Wmi.Query(@"root\cimv2", "SoftwareLicensingService", null, out _, 30)?.FirstOrDefault();
        var kms = new[] { p?.Str("KeyManagementServiceMachine"), p?.Str("DiscoveredKeyManagementServiceMachineName"), svc?.Str("KeyManagementServiceMachine"), svc?.Str("DiscoveredKeyManagementServiceMachineName") }
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
        bool? oem = svc is null ? null : !string.IsNullOrWhiteSpace(svc.Str("OA3xOriginalProductKey"));
        return new WindowsLicence(p?.Num("LicenseStatus") is ulong ls ? (int)ls : null, p?.Str("Description"), p?.Str("PartialProductKey"),
            p?.Num("GracePeriodRemaining") is ulong g ? (long)g : null, AskWindows(), oem, kms, p?.Str("Name"));
    }

    public static InfoSection Section(out bool? activated)
    {
        var sec = new InfoSection("licence", Loc.T("s.licence"));
        var l = Read(out var state);
        activated = l.LicenceStatus is null ? null : l.LicenceStatus == 1;
        var verdict = Assess(l);
        sec.Add(Loc.T("l.licVerdict"), verdict == LicenceVerdict.Unknown ? null : Loc.T("lic." + verdict), whenMissing: state);
        sec.Add(Loc.T("l.licActivation"), l.LicenceStatus is null ? null : Loc.T("licst." + Math.Clamp(l.LicenceStatus.Value, 0, 6)), whenMissing: state);
        sec.Add(Loc.T("l.licGenuine"), l.Genuine == GenuineState.Unknown ? null : Loc.T("gen." + l.Genuine));
        var ch = Channel(l.Description);
        sec.Add(Loc.T("l.licChannel"), ch == LicenceChannel.Unknown ? null : Loc.T("ch." + ch), whenMissing: state);
        if (l.LicenceStatus == 1) sec.Add(Loc.T("l.licValidity"), l.GraceMinutes is null ? null : l.GraceMinutes == 0 ? Loc.T("lic.permanent") : $"{l.GraceMinutes / 1440} {Loc.T("d.days")} ({Loc.T("lic.renews")})");
        else if (l.GraceMinutes is > 0) sec.Add(Loc.T("l.licValidity"), $"{l.GraceMinutes / 1440} {Loc.T("d.days")}");
        sec.Add(Loc.T("l.licKey"), l.KeyLast5 is null ? null : "•••••-•••••-•••••-•••••-" + l.KeyLast5, sensitive: true, whenMissing: state);   // only the last five characters exist here
        sec.Add(Loc.T("l.licOem"), Loc.YesNo(l.OemKeyInFirmware));
        if (l.KmsHost is not null) sec.Add(Loc.T("l.licKms"), l.KmsHost + (IsLoopbackHost(l.KmsHost) ? " · " + Loc.T("lic.kmsLocal") : ""), sensitive: true);
        sec.Add(Loc.T("l.note"), Loc.T(verdict == LicenceVerdict.GenuineVolume ? "lic.noteVolume" : "lic.note"));
        return sec;
    }
}
