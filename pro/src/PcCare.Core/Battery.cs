namespace PcCare.Core;

/// <summary>"No battery" and "could not find out" are different answers.</summary>
public enum BatteryPresence { Present, Absent, Unknown }

/// <summary>One physical battery pack. Laptops with two packs report two instances.</summary>
public sealed record BatteryUnit(string Instance, ulong? DesignMwh, ulong? FullMwh, ulong? Cycles)
{
    /// <summary>Unknown when either capacity is missing or zero; never above 100.</summary>
    public int? HealthPercent => DesignMwh is null or 0 || FullMwh is null or 0 ? null : (int)Math.Min(100, Math.Round(FullMwh.Value * 100.0 / DesignMwh.Value));
}

public sealed record BatteryReport(BatteryPresence Presence, PowerStatus Power, int? ChargePercent, int? MinutesToFull, IReadOnlyList<BatteryUnit> Units, InfoState DetailState)
{
    public int? WorstHealthPercent => Units.Select(u => u.HealthPercent).Where(h => h is not null).DefaultIfEmpty(null).Min();
}

public static class Battery
{
    /// <summary>Joins the three per-battery WMI classes on their instance name, so values of pack A are never mixed with pack B.</summary>
    public static List<BatteryUnit> Combine(IEnumerable<(string instance, ulong? value)> design, IEnumerable<(string instance, ulong? value)> full, IEnumerable<(string instance, ulong? value)> cycles)
    {
        static ulong? Clean(ulong? v) => v is null or 0 ? null : v;
        var d = design.GroupBy(x => x.instance).ToDictionary(g => g.Key, g => Clean(g.First().value), StringComparer.OrdinalIgnoreCase);
        var f = full.GroupBy(x => x.instance).ToDictionary(g => g.Key, g => Clean(g.First().value), StringComparer.OrdinalIgnoreCase);
        var c = cycles.GroupBy(x => x.instance).ToDictionary(g => g.Key, g => Clean(g.First().value), StringComparer.OrdinalIgnoreCase);
        return d.Keys.Union(f.Keys, StringComparer.OrdinalIgnoreCase).Union(c.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
            .Select(k => new BatteryUnit(k, d.GetValueOrDefault(k), f.GetValueOrDefault(k), c.GetValueOrDefault(k))).ToList();
    }

    /// <summary>Decides presence from the Win32 power flag (reliable for "no battery") and the WMI answer.</summary>
    public static BatteryPresence DecidePresence(ChargeState charge, int? wmiBatteryRows)
    {
        if (charge == ChargeState.NoBattery) return BatteryPresence.Absent;
        if (wmiBatteryRows > 0) return BatteryPresence.Present;
        if (charge != ChargeState.Unknown) return BatteryPresence.Present;   // Windows reports a charge state, so a battery exists
        return BatteryPresence.Unknown;                                        // query failed or empty, and the power flag is unknown too
    }

    static IEnumerable<(string, ulong?)> Read(string cls, string prop, out WmiStatus status)
    {
        var rows = Wmi.Query(@"root\wmi", cls, null, out status);
        return rows is null ? Array.Empty<(string, ulong?)>() : rows.Select(r => (r.Str("InstanceName") ?? "0", r.Num(prop))).ToList();
    }

    public static BatteryReport Read()
    {
        var power = Power.Read();
        var win32 = Wmi.Query(@"root\cimv2", "Win32_Battery", null, out var st);
        var presence = DecidePresence(power.Charge, win32?.Count);
        if (presence == BatteryPresence.Absent) return new BatteryReport(presence, power, null, null, Array.Empty<BatteryUnit>(), InfoState.NotSupported);
        var design = Read("BatteryStaticData", "DesignedCapacity", out var s1);
        var full = Read("BatteryFullChargedCapacity", "FullChargedCapacity", out var s2);
        var cycles = Read("BatteryCycleCount", "CycleCount", out _);
        var units = Combine(design, full, cycles);
        var detail = s1 == WmiStatus.AccessDenied || s2 == WmiStatus.AccessDenied || st == WmiStatus.AccessDenied ? InfoState.AccessDenied : InfoState.Unknown;
        var first = win32?.FirstOrDefault();
        int? pct = power.Percent ?? (first?.Num("EstimatedChargeRemaining") is ulong c && c <= 100 ? (int)c : null);
        // Win32_Battery.TimeToFullCharge is in minutes; firmware often reports a huge sentinel when it does not know.
        var ttf = first?.Num("TimeToFullCharge");
        int? toFull = power.Charge == ChargeState.Charging && ttf is > 0 and < 1440 ? (int)ttf.Value : null;
        return new BatteryReport(presence, power, pct, toFull, units, detail);
    }

    public static void AddItems(InfoSection sec, BatteryReport bat)
    {
        sec.Add(Loc.T("l.charge"), bat.ChargePercent is null ? null : "%" + bat.ChargePercent);
        sec.Add(Loc.T("l.batStatus"), bat.Power.Charge == ChargeState.Unknown ? null : Power.ChargeText(bat.Power.Charge));
        if (bat.Power.Charge == ChargeState.Discharging) sec.Add(Loc.T("l.remaining"), Power.Duration(bat.Power.Remaining));
        if (bat.Power.Charge == ChargeState.Charging) sec.Add(Loc.T("l.toFull"), bat.MinutesToFull is null ? null : Power.Duration(TimeSpan.FromMinutes(bat.MinutesToFull.Value)));
        if (bat.Units.Count == 0)
        {
            sec.Add(Loc.T("l.design"), null, whenMissing: bat.DetailState);
            sec.Add(Loc.T("l.batHealth"), null, whenMissing: bat.DetailState);
            return;
        }
        int n = 0;
        foreach (var u in bat.Units)
        {
            var tag = bat.Units.Count > 1 ? $" ({++n})" : "";
            sec.Add(Loc.T("l.design") + tag, u.DesignMwh is null ? null : (u.DesignMwh.Value / 1000.0).ToString("0.#") + " Wh", whenMissing: bat.DetailState);
            sec.Add(Loc.T("l.full") + tag, u.FullMwh is null ? null : (u.FullMwh.Value / 1000.0).ToString("0.#") + " Wh", whenMissing: bat.DetailState);
            sec.Add(Loc.T("l.batHealth") + tag, u.HealthPercent is null ? null : "%" + u.HealthPercent, whenMissing: bat.DetailState);
            sec.Add(Loc.T("l.cycles") + tag, u.Cycles?.ToString(), whenMissing: bat.DetailState);
        }
    }
}
