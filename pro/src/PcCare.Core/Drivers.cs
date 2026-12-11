namespace PcCare.Core;

/// <summary>Read-only driver inventory. Nothing here installs, removes or changes a driver.</summary>
public static class DriverInventory
{
    public static readonly string[] Columns = { "c.device", "c.class", "c.provider", "c.version", "c.date", "c.signed", "c.inf" };

    /// <summary>Device Manager problem codes that users actually meet, in plain words.</summary>
    public static string CodeMeaning(int code) => code switch
    {
        1 => Loc.T("dc.1"), 3 => Loc.T("dc.3"), 10 => Loc.T("dc.10"), 12 => Loc.T("dc.12"), 14 => Loc.T("dc.14"), 18 => Loc.T("dc.18"),
        19 => Loc.T("dc.19"), 22 => Loc.T("dc.22"), 24 => Loc.T("dc.24"), 28 => Loc.T("dc.28"), 31 => Loc.T("dc.31"), 32 => Loc.T("dc.32"),
        37 => Loc.T("dc.37"), 39 => Loc.T("dc.39"), 43 => Loc.T("dc.43"), 45 => Loc.T("dc.45"), 52 => Loc.T("dc.52"),
        _ => Loc.T("dc.other")
    };

    public static TableResult Scan()
    {
        var res = new TableResult();
        var problems = Wmi.Query(@"root\cimv2", "Win32_PnPEntity", "ConfigManagerErrorCode<>0", out var pst, 30);
        if (problems is not null)
        {
            // Code 45 = device simply not connected right now; code 22 = disabled by the user. Neither is a fault.
            var real = problems.Where(p => p.Num("ConfigManagerErrorCode") is ulong c && c != 45 && c != 22).ToList();
            if (real.Count == 0) res.Notes.Add("[OK] " + Loc.T("drv.noProblems"));
            foreach (var p in real)
            {
                int code = (int)p.Num("ConfigManagerErrorCode")!.Value;
                res.Notes.Add($"[!!] {p.Str("Name") ?? p.Str("PNPDeviceID")}: {Loc.T("drv.code")} {code} · {CodeMeaning(code)}");
            }
        }
        var rows = Wmi.Query(@"root\cimv2", "Win32_PnPSignedDriver", null, out var st, 60);
        if (rows is null)
        {
            res.Sources.Add(new SourceStatus(Loc.T("src.drivers"), st == WmiStatus.NotFound ? OpStatus.NotSupported : OpStatus.Failed, Loc.T("drv.listFailed") + $" ({st})"));
            res.Status = TableResult.Combine(res.Sources);
            return res;
        }
        int unsigned = 0;
        foreach (var r in rows.OrderBy(x => x.Str("DeviceClass")).ThenBy(x => x.Str("DeviceName")))
        {
            var name = r.Str("DeviceName");
            if (name is null) continue;
            var provider = r.Str("DriverProviderName");
            bool? signed = r.Flag("IsSigned");
            if (signed == false) unsigned++;
            res.AddRow(r.Str("DeviceID") ?? "", name, r.Str("DeviceClass") ?? "", provider ?? "", r.Str("DriverVersion") ?? "", Fmt.Date(r.Date("DriverDate")) ?? "", signed is null ? Loc.T("unknown") : Loc.YesNo(signed), r.Str("InfName") ?? "");
        }
        if (unsigned > 0) res.Notes.Add($"[?] {unsigned} {Loc.T("drv.unsigned")}");
        res.Sources.Add(new SourceStatus(Loc.T("src.drivers"), OpStatus.Succeeded, $"{res.Rows.Count} {Loc.T("sw.records")}"));
        res.Sources.Add(new SourceStatus(Loc.T("src.problems"), problems is null ? OpStatus.Failed : OpStatus.Succeeded, problems is null ? Loc.T("drv.problemsUnknown") : ""));
        res.Status = TableResult.Combine(res.Sources);
        res.Notes.Add(Loc.T("drv.ageNote"));
        return res;
    }
}
