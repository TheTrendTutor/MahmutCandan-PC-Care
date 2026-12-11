using System.Runtime.InteropServices;

namespace PcCare.Core;

public enum PowerSource { Unknown, Ac, Battery }

/// <summary>"Plugged in" and "charging" are different things: a full or charge-limited battery is on AC but not charging.</summary>
public enum ChargeState { Unknown, NoBattery, Charging, Discharging, PluggedNotCharging }

public sealed record PowerStatus(PowerSource Source, ChargeState Charge, int? Percent, TimeSpan? Remaining);

/// <summary>Power state from the documented GetSystemPowerStatus call (no driver, no admin rights).</summary>
public static class Power
{
    [StructLayout(LayoutKind.Sequential)]
    struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus; public byte BatteryFlag; public byte BatteryLifePercent; public byte SystemStatusFlag;
        public uint BatteryLifeTime; public uint BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS status);

    public static PowerStatus Read()
    {
        try
        {
            if (!GetSystemPowerStatus(out var s)) return new PowerStatus(PowerSource.Unknown, ChargeState.Unknown, null, null);
            return Interpret(s.ACLineStatus, s.BatteryFlag, s.BatteryLifePercent, s.BatteryLifeTime);
        }
        catch { return new PowerStatus(PowerSource.Unknown, ChargeState.Unknown, null, null); }
    }

    /// <summary>Pure interpretation of the raw fields, including the 255 / 0xFFFFFFFF "unknown" sentinels.</summary>
    public static PowerStatus Interpret(byte acLine, byte flag, byte percent, uint lifeSeconds)
    {
        var source = acLine switch { 1 => PowerSource.Ac, 0 => PowerSource.Battery, _ => PowerSource.Unknown };
        ChargeState charge;
        if (flag == 255) charge = ChargeState.Unknown;
        else if ((flag & 128) != 0) charge = ChargeState.NoBattery;
        else if ((flag & 8) != 0) charge = ChargeState.Charging;
        else if (source == PowerSource.Battery) charge = ChargeState.Discharging;
        else if (source == PowerSource.Ac) charge = ChargeState.PluggedNotCharging;
        else charge = ChargeState.Unknown;
        int? pct = percent <= 100 && charge != ChargeState.NoBattery ? percent : null;
        TimeSpan? remaining = charge == ChargeState.Discharging && lifeSeconds != 0xFFFFFFFF && lifeSeconds > 0 && lifeSeconds < 7 * 86400
            ? TimeSpan.FromSeconds(lifeSeconds) : null;
        return new PowerStatus(source, charge, pct, remaining);
    }

    public static string ChargeText(ChargeState c) => c switch
    {
        ChargeState.Charging => Loc.T("p.charging"),
        ChargeState.Discharging => Loc.T("p.discharging"),
        ChargeState.PluggedNotCharging => Loc.T("p.plugged"),
        ChargeState.NoBattery => Loc.T("p.nobattery"),
        _ => Loc.T("unknown")
    };

    public static string? Duration(TimeSpan? t) => t is null ? null : $"{(int)t.Value.TotalHours} {Loc.T("d.hours")} {t.Value.Minutes} {Loc.T("d.min")}";
}
