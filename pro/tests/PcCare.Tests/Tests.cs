using System.Text.Json;
using PcCare.Core;
using Xunit;

// Loc.Lang is process-wide state, so tests must not run in parallel.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace PcCare.Tests;

public class HealthEngineTests
{
    static HealthInputs Good() => new()
    {
        DefenderManaged = true, RealtimeProtection = true, SignatureAgeDays = 0, FirewallAllOn = true, SecureBoot = true,
        DisksHealthy = true, MinFreePercent = 60, HasBattery = false, UnexpectedShutdowns14d = 0, PendingReboot = false,
        UptimeDays = 1, RamUsedPercent = 40, StartupCount = 5
    };

    [Fact] public void HealthySystemScores100WithFullCoverage()
    {
        var r = HealthEngine.Score(Good());
        Assert.Equal(100, r.Overall); Assert.Equal(r.Total, r.Measured); Assert.Empty(r.Findings);
    }

    [Fact] public void NothingMeasuredGivesUnknownNotAScore()
    {
        var r = HealthEngine.Score(new HealthInputs());
        Assert.Null(r.Overall); Assert.Null(r.Security); Assert.Null(r.Hardware); Assert.Null(r.Stability); Assert.Null(r.Performance);
        Assert.Equal(0, r.Measured); Assert.True(r.Total > 0);
    }

    [Fact] public void UnknownValuesAreNotCountedAsHealthy()
    {
        var i = Good(); i.FirewallAllOn = null; i.DisksHealthy = null;
        var r = HealthEngine.Score(i);
        Assert.Equal(r.Total - 2, r.Measured);
    }

    [Fact] public void RealtimeProtectionOffIsCritical()
    {
        var i = Good(); i.RealtimeProtection = false;
        var r = HealthEngine.Score(i);
        Assert.Equal(60, r.Security); Assert.Contains(r.Findings, f => f.Severity == Severity.Critical);
        Assert.True(r.Overall < 100);
    }

    [Fact] public void OtherAntivirusIsNotScoredAsDefenderOff()
    {
        var i = Good(); i.DefenderManaged = false; i.RealtimeProtection = null; i.SignatureAgeDays = null;
        var r = HealthEngine.Score(i);
        Assert.Equal(100, r.Security); Assert.DoesNotContain(r.Findings, f => f.Area == "security");
    }

    [Fact] public void UnhealthyDiskDominatesHardwareScore()
    {
        var i = Good(); i.DisksHealthy = false;
        var r = HealthEngine.Score(i);
        Assert.Equal(40, r.Hardware); Assert.Equal(Severity.Critical, r.Findings[0].Severity);
    }

    [Fact] public void UnexpectedShutdownsLowerStabilityButAreCapped()
    {
        var i = Good(); i.UnexpectedShutdowns14d = 1;
        Assert.Equal(85, HealthEngine.Score(i).Stability);
        i.UnexpectedShutdowns14d = 50;
        Assert.Equal(40, HealthEngine.Score(i).Stability);
    }

    [Fact] public void BatteryOnlyCountsOnDevicesWithBattery()
    {
        var desk = HealthEngine.Score(Good());
        var lap = Good(); lap.HasBattery = true; lap.BatteryHealthPercent = null;
        var r = HealthEngine.Score(lap);
        Assert.Equal(desk.Total + 1, r.Total); Assert.Equal(desk.Measured, r.Measured);
    }

    [Fact] public void ScoresNeverLeaveZeroToHundred()
    {
        var i = new HealthInputs { DefenderManaged = true, RealtimeProtection = false, SignatureAgeDays = 400, FirewallAllOn = false, SecureBoot = false,
            DisksHealthy = false, MinFreePercent = 1, HasBattery = true, BatteryHealthPercent = 10, UnexpectedShutdowns14d = 99, PendingReboot = true,
            UptimeDays = 99, RamUsedPercent = 99, StartupCount = 99 };
        var r = HealthEngine.Score(i);
        foreach (var v in new[] { r.Overall, r.Security, r.Hardware, r.Stability, r.Performance }) Assert.InRange(v!.Value, 0, 100);
    }
}

public class ExportTests
{
    static List<InfoSection> Sample()
    {
        var s = new InfoSection("computer", "Computer");
        s.Add("Model", "ABRA A7"); s.Add("Serial number", "SECRET-SERIAL-123", sensitive: true); s.Add("TPM", null); s.Add("Note", "a \"quoted\", <b>value</b>");
        return new List<InfoSection> { s };
    }

    [Theory] [InlineData("txt")] [InlineData("csv")] [InlineData("json")] [InlineData("html")]
    public void MaskedExportNeverContainsSensitiveValues(string fmt)
    {
        var t = fmt switch { "txt" => Exporter.ToText(Sample(), true), "csv" => Exporter.ToCsv(Sample(), true), "json" => Exporter.ToJson(Sample(), true), _ => Exporter.ToHtml(Sample(), true) };
        Assert.DoesNotContain("SECRET-SERIAL-123", t); Assert.Contains("ABRA A7", t); Assert.Contains(Exporter.Masked, t);
    }

    [Fact] public void UnmaskedExportKeepsValues() => Assert.Contains("SECRET-SERIAL-123", Exporter.ToText(Sample(), false));

    [Fact] public void UnknownIsWrittenAsUnknownNotEmpty() => Assert.Contains("TPM: " + Loc.T("unknown"), Exporter.ToText(Sample(), false));

    [Fact] public void JsonIsValidAndMarksUnknown()
    {
        using var doc = JsonDocument.Parse(Exporter.ToJson(Sample(), false));
        var items = doc.RootElement.GetProperty("sections")[0].GetProperty("items");
        Assert.False(items[2].GetProperty("known").GetBoolean());
        Assert.Equal(JsonValueKind.Null, items[2].GetProperty("value").ValueKind);
    }

    [Fact] public void HtmlEscapesContent()
    {
        var h = Exporter.ToHtml(Sample(), false);
        Assert.DoesNotContain("<b>value</b>", h); Assert.Contains("&lt;b&gt;", h);
    }

    [Fact] public void CsvEscapesQuotes() => Assert.Contains("\"a \"\"quoted\"\", <b>value</b>\"", Exporter.ToCsv(Sample(), false));
}

public class LocTests
{
    [Fact] public void EveryTextExistsInBothLanguages()
    {
        foreach (var k in Loc.Keys)
        {
            Loc.Lang = "tr"; var tr = Loc.T(k); Loc.Lang = "en"; var en = Loc.T(k);
            Assert.False(string.IsNullOrWhiteSpace(tr), k); Assert.False(string.IsNullOrWhiteSpace(en), k);
        }
    }

    [Fact] public void TurkishUpperCaseUsesTurkishRules()
    {
        Loc.Lang = "tr"; Assert.Equal("KARARLILIK", Loc.Upper("Kararlılık")); Assert.Equal("İŞLEMCİ", Loc.Upper("İşlemci"));
        Loc.Lang = "en"; Assert.Equal("SECURITY", Loc.Upper("Security"));
    }

    [Fact] public void UnknownIsNeverRenderedAsYesOrNo()
    {
        Loc.Lang = "en";
        Assert.Equal("Unknown", Loc.YesNo(null)); Assert.Equal("Unknown", Loc.OnOff(null));
    }
}

public class ToolsAndModelTests
{
    [Fact] public void ToolIdsAreUniqueAndComplete()
    {
        Assert.Equal(WindowsTools.All.Count, WindowsTools.All.Select(t => t.Id).Distinct().Count());
        Assert.All(WindowsTools.All, t => { Assert.NotEmpty(t.File); Assert.NotEmpty(t.Tr); Assert.NotEmpty(t.En); Assert.NotEmpty(t.TrDesc); Assert.NotEmpty(t.EnDesc); });
        Assert.Null(WindowsTools.Find("cmd /c anything"));
    }

    [Fact] public void ToolListContainsNoShellOrScriptHost()
    {
        var banned = new[] { "cmd", "powershell", "pwsh", "wscript", "cscript", "mshta", "regedit", "rundll32" };
        Assert.DoesNotContain(WindowsTools.All, t => banned.Any(b => t.File.StartsWith(b, StringComparison.OrdinalIgnoreCase)));
    }

    [Fact] public void OperationStatusHasTheNineAgreedStates() => Assert.Equal(9, Enum.GetValues<OpStatus>().Length);

    [Fact] public void ChassisTypesMapToDeviceTypes()
    {
        Loc.Lang = "en";
        Assert.Equal("All-in-One", Inventory.DeviceTypeFromChassis(new[] { 13 }, "IdeaCentre"));
        Assert.Equal("Laptop", Inventory.DeviceTypeFromChassis(new[] { 10 }, "ABRA"));
        Assert.Equal("Desktop", Inventory.DeviceTypeFromChassis(new[] { 3 }, "PC"));
        Assert.Equal("Virtual machine", Inventory.DeviceTypeFromChassis(new[] { 3 }, "Virtual Machine"));
        Assert.Null(Inventory.DeviceTypeFromChassis(Array.Empty<int>(), "X"));
    }

    static readonly PowerStatus Ac = new(PowerSource.Ac, ChargeState.Charging, 80, null);

    [Fact] public void BatteryHealthIsUnknownWithoutDesignCapacity()
    {
        Assert.Null(new Inventory.BatteryInfo(80, Ac, null, 40000, null).HealthPercent);
        Assert.Null(new Inventory.BatteryInfo(80, Ac, 0, 40000, null).HealthPercent);
        Assert.Null(new Inventory.BatteryInfo(80, Ac, 50000, 0, null).HealthPercent);
        Assert.Equal(80, new Inventory.BatteryInfo(80, Ac, 50000, 40000, null).HealthPercent);
        Assert.Equal(100, new Inventory.BatteryInfo(80, Ac, 50000, 52000, null).HealthPercent);
    }

    [Fact] public void BytesFormatting()
    {
        Assert.Null(Fmt.Bytes(null));
        Assert.StartsWith("16", Fmt.Bytes(16UL * 1024 * 1024 * 1024));
        Assert.EndsWith("GB", Fmt.Bytes(16UL * 1024 * 1024 * 1024));
    }
}

/// <summary>These run against the real machine (the CI runner): they prove the collectors work on Windows.</summary>
public class LiveSystemTests
{
    [Fact] public void InventoryReadsThisMachine()
    {
        Loc.Lang = "en";
        var s = Inventory.Collect();
        Assert.True(s.Sections.Count >= 7, "sections: " + string.Join(",", s.Sections.Select(x => x.Key)));
        Assert.False(string.IsNullOrWhiteSpace(s.Cpu));
        Assert.False(string.IsNullOrWhiteSpace(s.Os));
        Assert.True(s.RamBytes > 1024UL * 1024 * 1024);
        Assert.Contains(s.Sections, x => x.Key == "storage" && x.Items.Count > 0);
        Assert.All(s.Sections, sec => Assert.All(sec.Items, i => Assert.False(string.IsNullOrWhiteSpace(i.Label))));
    }

    [Fact] public void HealthCollectorProducesAScoreOnThisMachine()
    {
        var r = HealthEngine.Score(HealthCollector.Collect());
        Assert.NotNull(r.Overall); Assert.InRange(r.Overall!.Value, 0, 100);
        Assert.True(r.Measured >= 5, $"measured {r.Measured}/{r.Total}");
    }

    [Fact] public void MaskedReportOfThisMachineHidesComputerName()
    {
        var s = Inventory.Collect();
        Assert.DoesNotContain(Environment.MachineName, Exporter.ToText(s.Sections, true));
        Assert.Contains(Environment.MachineName, Exporter.ToText(s.Sections, false));
    }

    [Fact] public void EventLogCanBeQueried() => Assert.NotNull(HealthCollector.CountKernelPower41(14));
}


public class PowerTests
{
    [Fact] public void PluggedInIsNotTheSameAsCharging()
    {
        Assert.Equal(ChargeState.Charging, Power.Interpret(1, 8, 55, 0xFFFFFFFF).Charge);
        Assert.Equal(ChargeState.PluggedNotCharging, Power.Interpret(1, 1, 100, 0xFFFFFFFF).Charge);
        Assert.Equal(ChargeState.Discharging, Power.Interpret(0, 1, 70, 5400).Charge);
    }

    [Fact] public void NoBatteryAndUnknownSentinels()
    {
        var desk = Power.Interpret(1, 128, 255, 0xFFFFFFFF);
        Assert.Equal(ChargeState.NoBattery, desk.Charge); Assert.Null(desk.Percent); Assert.Null(desk.Remaining);
        var unk = Power.Interpret(255, 255, 255, 0xFFFFFFFF);
        Assert.Equal(PowerSource.Unknown, unk.Source); Assert.Equal(ChargeState.Unknown, unk.Charge); Assert.Null(unk.Percent);
    }

    [Fact] public void RemainingTimeOnlyWhileDischargingAndOnlyWhenReported()
    {
        Assert.Equal(TimeSpan.FromSeconds(5400), Power.Interpret(0, 1, 70, 5400).Remaining);
        Assert.Null(Power.Interpret(0, 1, 70, 0xFFFFFFFF).Remaining);
        Assert.Null(Power.Interpret(1, 8, 70, 5400).Remaining);
    }

    [Fact] public void ReadsThisMachineWithoutThrowing() => Assert.NotNull(Power.Read());
}

public class HardeningTests
{
    [Theory] [InlineData("=HYPERLINK(\"http://x\")")] [InlineData("+1+1")] [InlineData("-2")] [InlineData("@SUM(A1)")] [InlineData("\tx")]
    public void CsvCellsThatLookLikeFormulasAreNeutralised(string cell) => Assert.StartsWith("\"'", Exporter.Csv(cell));

    [Fact] public void OrdinaryCsvCellsAreUnchanged() => Assert.Equal("\"Intel Core i7\"", Exporter.Csv("Intel Core i7"));

    [Fact] public void MissingValuesCarryTheirReason()
    {
        Loc.Lang = "en";
        var s = new InfoSection("x", "X");
        s.Add("TPM", null, whenMissing: InfoState.AccessDenied); s.Add("Fan", null, whenMissing: InfoState.NotSupported); s.Add("Temp", null); s.Add("CPU", "i7");
        Assert.Equal("Administrator rights required", s.Items[0].Display);
        Assert.Equal("Not supported", s.Items[1].Display);
        Assert.Equal("Unknown", s.Items[2].Display);
        Assert.Equal(InfoState.Known, s.Items[3].State);
        Assert.Contains("TPM: Administrator rights required", Exporter.ToText(new[] { s }, true));
    }

    [Fact] public void TooLittleDataGivesNoOverallScore()
    {
        var r = HealthEngine.Score(new HealthInputs { RamUsedPercent = 30, UptimeDays = 1 });
        Assert.True(r.InsufficientData); Assert.Null(r.Overall); Assert.NotNull(r.Performance);
    }

    [Fact] public void UnknownSecurityIsCalledOutWhenAScoreIsStillGiven()
    {
        var i = new HealthInputs { DefenderManaged = false, DisksHealthy = true, MinFreePercent = 50, UnexpectedShutdowns14d = 0, PendingReboot = false, UptimeDays = 1, RamUsedPercent = 30, StartupCount = 3 };
        var r = HealthEngine.Score(i);
        Assert.NotNull(r.Overall); Assert.Null(r.Security); Assert.Contains(r.Findings, f => f.Area == "security");
    }

    [Theory] [InlineData("Ethernet", "Intel(R) Ethernet Connection", false)] [InlineData("Wi-Fi", "Intel(R) Wi-Fi 6 AX201 160MHz", false)]
    [InlineData("vEthernet (Default Switch)", "Hyper-V Virtual Ethernet Adapter", true)] [InlineData("CloudflareWARP", "Cloudflare WARP Interface Tunnel", true)]
    [InlineData("OpenVPN", "TAP-Windows Adapter V9", true)] [InlineData("Ethernet 3", "WireGuard Tunnel", true)]
    public void VirtualAndVpnAdaptersAreNotCountedTwice(string name, string desc, bool isVirtual) => Assert.Equal(isVirtual, Modules.IsVirtualAdapter(name, desc));
}

public class WingetParserTests
{
    [Fact] public void RealSample()
    {
        var (p, skipped) = WingetParser.Parse(new[] {
            "Name            Id               Version             Available            Source",
            "--------------------------------------------------------------------------------",
            "CapCut          ByteDance.CapCut 9.9.0.4252          10.0.0.4298          winget",
            "Grok Bot 1.9.0  xAI.GrokBot      1.9.0               1.11.0               winget",
            "Roblox Player   Roblox.Roblox    Unknown             0.747                winget",
            "3 upgrades available." });
        Assert.Equal(3, p.Count); Assert.Equal(0, skipped);
        Assert.Equal(new WingetPackage("Grok Bot 1.9.0", "xAI.GrokBot", "1.9.0", "1.11.0", "winget"), p[1]);
    }

    [Fact] public void LocalizedHeaderLessThanVersionStoreIdAndTruncatedId()
    {
        var (p, skipped) = WingetParser.Parse(new[] {
            "Ad        Kimlik          Sürüm    Mevcut  Kaynak", "-------------------------------------------------",
            "Some App  Vendor.App      < 4.5.0  5.0.0   winget", "WhatsApp  9NKSQGP7F2NH    2.1      2.2     msstore",
            "Long Name Vendor.LongPack… 1.0     2.0     winget", "3 yükseltme var." });
        Assert.Equal(2, p.Count); Assert.Equal(1, skipped);
        Assert.Equal("< 4.5.0", p[0].Current); Assert.Equal("msstore", p[1].Source);
    }

    [Fact] public void NoTableMeansNoPackages() => Assert.Empty(WingetParser.Parse(new[] { "No installed package found matching input criteria." }).packages);
}

/// <summary>New read-only modules against the real machine (CI runner).</summary>
public class LiveModuleTests
{
    [Fact] public void DriverInventoryListsDrivers()
    {
        var r = DriverInventory.Scan();
        Assert.NotEqual(OpStatus.Failed, r.Status); Assert.True(r.Rows.Count > 10, "drivers: " + r.Rows.Count);
        Assert.All(r.Rows, row => Assert.Equal(DriverInventory.Columns.Length, row.Length));
    }

    [Fact] public void InstalledProgramsAreListed()
    {
        var r = InstalledPrograms.Scan();
        Assert.True(r.Rows.Count > 5, "programs: " + r.Rows.Count);
        Assert.All(r.Rows, row => { Assert.Equal(InstalledPrograms.Columns.Length, row.Length); Assert.False(string.IsNullOrWhiteSpace(row[0])); });
    }

    [Fact] public void ModulePagesProduceSections()
    {
        Assert.NotEmpty(Modules.SecuritySections()); Assert.NotEmpty(Modules.EnergySections());
        Assert.NotEmpty(Modules.StorageSections()); Assert.NotEmpty(Modules.NetworkSections());
        Assert.All(Modules.SecuritySections().SelectMany(s => s.Items), i => Assert.False(string.IsNullOrWhiteSpace(i.Display)));
    }

    [Fact] public void EveryColumnAndProblemCodeHasText()
    {
        foreach (var c in DriverInventory.Columns.Concat(InstalledPrograms.Columns).Concat(UpdateScanner.Columns)) Assert.True(Loc.Has(c), c);
        foreach (var code in new[] { 1, 10, 22, 28, 31, 43, 45, 999 }) Assert.False(DriverInventory.CodeMeaning(code).StartsWith("dc."), code.ToString());
    }
}
