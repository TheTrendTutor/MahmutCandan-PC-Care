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
        ProtectionActive = true, SignatureAgeDays = 0, FirewallAllOn = true, SecureBoot = true,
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
        var i = Good(); i.ProtectionActive = false;
        var r = HealthEngine.Score(i);
        Assert.Equal(60, r.Security); Assert.Contains(r.Findings, f => f.Severity == Severity.Critical);
        Assert.True(r.Overall < 100);
    }

    [Fact] public void VerifiedThirdPartyAntivirusScoresFullWithoutDefenderSignatures()
    {
        var i = Good(); i.ProtectionActive = true; i.ProtectionSource = "Other AV"; i.SignatureAgeDays = null;
        var r = HealthEngine.Score(i);
        Assert.Equal(100, r.Security); Assert.DoesNotContain(r.Findings, f => f.Area == "security");
    }

    // audit P1-02: Defender passive and no verified third-party product must never read as "100".
    [Fact] public void UnverifiedProtectionGivesNoSecurityScoreEvenIfFirewallAndSecureBootAreFine()
    {
        var i = Good(); i.ProtectionActive = null; i.SignatureAgeDays = null;
        var r = HealthEngine.Score(i);
        Assert.Null(r.Security);
        Assert.Contains(r.Findings, f => f.Area == "security" && f.Severity == Severity.Warning);
        Assert.Equal(new Coverage(2, 3), r.SecurityCoverage);
    }

    // audit P1-03
    [Fact] public void CoverageIsReportedPerCategory()
    {
        var i = Good(); i.PendingReboot = null; i.UptimeDays = null;
        var r = HealthEngine.Score(i);
        Assert.Equal(new Coverage(1, 3), r.StabilityCoverage);
        Assert.Equal(r.SecurityCoverage.Total, r.SecurityCoverage.Measured);
        Assert.Equal(r.Measured, r.SecurityCoverage.Measured + r.HardwareCoverage.Measured + r.StabilityCoverage.Measured + r.PerformanceCoverage.Measured);
    }

    [Fact] public void ACriticalFindingCapsTheOverallScore()
    {
        var i = Good(); i.FirewallAllOn = false;                 // only problem on an otherwise perfect PC
        var r = HealthEngine.Score(i);
        Assert.Equal(75, r.Security);
        Assert.Equal(HealthEngine.CriticalCap, r.Overall); Assert.True(r.CappedByCritical);
        var fine = HealthEngine.Score(Good());
        Assert.False(fine.CappedByCritical);
    }

    [Fact] public void BatteryOfUnknownPresenceCountsAsUnmeasuredNotAsAbsent()
    {
        var i = Good(); i.HasBattery = null; i.BatteryHealthPercent = null;
        var r = HealthEngine.Score(i);
        Assert.Equal(new Coverage(2, 3), r.HardwareCoverage);
    }

    [Theory]
    [InlineData(true, true, true)] [InlineData(true, false, false)] [InlineData(true, null, null)]
    public void DefenderActiveDecidesProtectionItself(bool enabled, bool? realtime, bool? expected)
    {
        var (active, source, _) = HealthCollector.DecideProtection(enabled, realtime, 1, null);
        Assert.Equal(expected, active); Assert.Equal("Microsoft Defender", source);
    }

    [Fact] public void ThirdPartyProtectionMustBeReportedEnabledBySecurityCenter()
    {
        var on = new[] { new AvProduct("Windows Defender", false), new AvProduct("Other AV", true) };
        var off = new[] { new AvProduct("Windows Defender", false), new AvProduct("Other AV", false) };
        var unknown = new[] { new AvProduct("Other AV", (bool?)null) };
        Assert.Equal((true, "Other AV", (int?)null), HealthCollector.DecideProtection(false, null, null, on));
        Assert.False(HealthCollector.DecideProtection(false, null, null, off).active);          // really unprotected
        Assert.Null(HealthCollector.DecideProtection(false, null, null, unknown).active);        // cannot be verified
        Assert.Null(HealthCollector.DecideProtection(false, null, null, null).active);           // Security Center unreadable
        Assert.Null(HealthCollector.DecideProtection(null, null, null, null).active);            // nothing readable
        Assert.Null(HealthCollector.DecideProtection(null, null, null, off).active);             // Defender unreadable: no verdict
    }

    [Theory] [InlineData(397568UL, true)] [InlineData(266240UL, true)] [InlineData(393472UL, false)] [InlineData(262144UL, false)]
    public void SecurityCenterProductStateIsDecoded(ulong state, bool enabled) => Assert.Equal(enabled, HealthCollector.DecodeWscEnabled(state));
    [Fact] public void MissingProductStateIsUnknown() => Assert.Null(HealthCollector.DecodeWscEnabled(null));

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
        Assert.Null(new BatteryUnit("a", null, 40000, null).HealthPercent);
        Assert.Null(new BatteryUnit("a", 0, 40000, null).HealthPercent);
        Assert.Null(new BatteryUnit("a", 50000, 0, null).HealthPercent);
        Assert.Equal(80, new BatteryUnit("a", 50000, 40000, null).HealthPercent);
        Assert.Equal(100, new BatteryUnit("a", 50000, 52000, null).HealthPercent);
    }

    // audit P1-05
    [Fact] public void TwoBatteriesAreMatchedByInstanceNotByOrder()
    {
        var units = Battery.Combine(
            design: new[] { ("BAT_A", (ulong?)50000), ("BAT_B", (ulong?)20000) },
            full:   new[] { ("BAT_B", (ulong?)10000), ("BAT_A", (ulong?)45000) },     // different order on purpose
            cycles: new[] { ("BAT_A", (ulong?)120) });
        Assert.Equal(2, units.Count);
        Assert.Equal(90, units.Single(u => u.Instance == "BAT_A").HealthPercent);
        Assert.Equal(50, units.Single(u => u.Instance == "BAT_B").HealthPercent);
        Assert.Equal(120UL, units.Single(u => u.Instance == "BAT_A").Cycles);
        Assert.Null(units.Single(u => u.Instance == "BAT_B").Cycles);
        var report = new BatteryReport(BatteryPresence.Present, Ac, 80, null, units, InfoState.Unknown);
        Assert.Equal(50, report.WorstHealthPercent);
    }

    [Fact] public void BatteryQueryFailureIsNotTheSameAsNoBattery()
    {
        Assert.Equal(BatteryPresence.Absent, Battery.DecidePresence(ChargeState.NoBattery, null));
        Assert.Equal(BatteryPresence.Absent, Battery.DecidePresence(ChargeState.NoBattery, 0));
        Assert.Equal(BatteryPresence.Unknown, Battery.DecidePresence(ChargeState.Unknown, null));   // query failed
        Assert.Equal(BatteryPresence.Unknown, Battery.DecidePresence(ChargeState.Unknown, 0));
        Assert.Equal(BatteryPresence.Present, Battery.DecidePresence(ChargeState.Unknown, 1));
        Assert.Equal(BatteryPresence.Present, Battery.DecidePresence(ChargeState.Charging, null));  // WMI failed but Windows reports charging
        Assert.Null(new BatteryReport(BatteryPresence.Present, Ac, 80, null, Array.Empty<BatteryUnit>(), InfoState.Unknown).WorstHealthPercent);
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
        var i = new HealthInputs { DisksHealthy = true, MinFreePercent = 50, UnexpectedShutdowns14d = 0, PendingReboot = false, UptimeDays = 1, RamUsedPercent = 30, StartupCount = 3 };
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
        // audit P1-09: every row has its own identity (registry location), so nothing is merged by name
        Assert.Equal(r.Rows.Count, r.RowIds.Count); Assert.Equal(r.RowIds.Count, r.RowIds.Distinct().Count());
        Assert.NotEmpty(r.Sources);
    }

    [Fact] public void DxgiReportsAdaptersOrIsCleanlyUnavailable()
    {
        var a = Dxgi.Adapters();            // CI runners have at least the software adapter
        if (a is null) return;
        Assert.All(a, x => Assert.False(string.IsNullOrWhiteSpace(x.Description)));
    }

    [Fact] public void PendingRebootGivesAnAnswerOnAReadableRegistry() => Assert.NotNull(Inventory.PendingReboot());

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


// audit P0-03 / P1-01: "found nothing", "not available", "refused" and "broken" must be different outcomes.
public class UpdateSourceTests
{
    const string Table = "Name   Id          Version  Available  Source\n-----------------------------------------------\nApp A  Vendor.AppA 1.0      2.0        winget\n1 upgrades available.";
    public UpdateSourceTests() { Loc.Lang = "en"; }

    [Fact] public void MissingWingetIsNotSupportedNotSuccess()
    {
        var res = new TableResult();
        var s = UpdateScanner.Winget(res, new ToolRun(false, false, -1, "", ""), false);
        Assert.Equal(OpStatus.NotSupported, s.Status); Assert.Empty(res.Rows);
    }

    [Fact] public void WingetTimeoutIsFailure() =>
        Assert.Equal(OpStatus.Failed, UpdateScanner.Winget(new TableResult(), new ToolRun(true, true, -1, "", ""), true).Status);

    [Fact] public void WingetErrorExitCodeIsFailureEvenWithoutOutput()
    {
        var res = new TableResult();
        var s = UpdateScanner.Winget(res, new ToolRun(true, false, unchecked((int)0x8A150011), "", "Failed when opening source(s)"), false);
        Assert.Equal(OpStatus.Failed, s.Status); Assert.Empty(res.Rows);
        Assert.Contains("8A150011", s.Message); Assert.Contains("agreements", s.Message);   // hint only when not accepted
        var accepted = UpdateScanner.Winget(new TableResult(), new ToolRun(true, false, unchecked((int)0x8A150011), "", "x failed"), true);
        Assert.DoesNotContain("agreements", accepted.Message);
    }

    [Fact] public void WingetErrorExitCodeIsFailureEvenIfATableWasPrinted()
    {
        var res = new TableResult();
        Assert.Equal(OpStatus.Failed, UpdateScanner.Winget(res, new ToolRun(true, false, 1, Table, ""), true).Status);
        Assert.Empty(res.Rows);
    }

    [Fact] public void ZeroUpdatesIsSuccessWithZeroRows()
    {
        var res = new TableResult();
        var s = UpdateScanner.Winget(res, new ToolRun(true, false, 0, "No installed package found matching input criteria.", ""), true);
        Assert.Equal(OpStatus.Succeeded, s.Status); Assert.Empty(res.Rows); Assert.StartsWith("0 ", s.Message);
        Assert.Equal(OpStatus.Succeeded, UpdateScanner.Winget(new TableResult(), new ToolRun(true, false, unchecked((int)0x8A15002B), "", ""), true).Status);
    }

    [Fact] public void UpdatesAreListedWithPackageIdentity()
    {
        var res = new TableResult();
        var s = UpdateScanner.Winget(res, new ToolRun(true, false, 0, Table, ""), true);
        Assert.Equal(OpStatus.Succeeded, s.Status); Assert.Single(res.Rows);
        Assert.Equal("winget|winget|Vendor.AppA", res.RowIds[0]);
        Assert.Equal(UpdateScanner.Columns.Length, res.Rows[0].Length);
    }

    [Theory]
    [InlineData(2, 0, OpStatus.Succeeded)] [InlineData(2, 1, OpStatus.PartiallySucceeded)] [InlineData(3, 0, OpStatus.PartiallySucceeded)]
    [InlineData(4, 0, OpStatus.Failed)] [InlineData(5, 0, OpStatus.Cancelled)] [InlineData(0, 0, OpStatus.Unknown)] [InlineData(1, 0, OpStatus.Unknown)]
    public void WindowsUpdateResultCodesAreMapped(int code, int warnings, OpStatus expected) => Assert.Equal(expected, UpdateScanner.MapWuResult(code, warnings));

    [Fact] public void OverallStatusReflectsEverySource()
    {
        static SourceStatus S(OpStatus s) => new("x", s, "");
        Assert.Equal(OpStatus.Succeeded, TableResult.Combine(new[] { S(OpStatus.Succeeded), S(OpStatus.Succeeded) }));
        Assert.Equal(OpStatus.PartiallySucceeded, TableResult.Combine(new[] { S(OpStatus.Succeeded), S(OpStatus.Failed) }));
        Assert.Equal(OpStatus.PartiallySucceeded, TableResult.Combine(new[] { S(OpStatus.Succeeded), S(OpStatus.NotSupported) }));
        Assert.Equal(OpStatus.Failed, TableResult.Combine(new[] { S(OpStatus.Failed), S(OpStatus.NotSupported) }));
        Assert.Equal(OpStatus.Failed, TableResult.Combine(new[] { S(OpStatus.Failed), S(OpStatus.Failed) }));
        Assert.Equal(OpStatus.NotSupported, TableResult.Combine(new[] { S(OpStatus.NotSupported), S(OpStatus.NotSupported) }));
        Assert.Equal(OpStatus.Unknown, TableResult.Combine(Array.Empty<SourceStatus>()));
    }

    [Fact] public void EveryOperationStatusHasText()
    {
        foreach (var st in Enum.GetNames<OpStatus>()) Assert.True(Loc.Has("st." + st), st);
    }
}

public class MiscAlpha4Tests
{
    [Theory] [InlineData("20261211", "2026-12-11")] [InlineData("", "")] [InlineData(null, "")] [InlineData("2026121", "")] [InlineData("12/11/26", "")] [InlineData("2026-12-", "")]
    public void InstallDateIsFormattedOrLeftEmpty(string? raw, string expected) => Assert.Equal(expected, InstalledPrograms.FormatInstallDate(raw));

    [Fact] public void DxgiAdapterIsMatchedByVendorAndDevice()
    {
        var list = new[]
        {
            new DxgiAdapter("Intel(R) UHD Graphics", 0x8086, 0xA7A8, 128UL << 20, 0, 8UL << 30, false),
            new DxgiAdapter("NVIDIA GeForce RTX 4060 Laptop GPU", 0x10DE, 0x28E0, 8UL << 30, 0, 8UL << 30, false),
            new DxgiAdapter("Microsoft Basic Render Driver", 0x1414, 0x8C, 0, 0, 8UL << 30, true),
        };
        Assert.Equal(8UL << 30, Dxgi.Match(list, @"PCI\VEN_10DE&DEV_28E0&SUBSYS_13D21558&REV_A1\4&1", "whatever")!.DedicatedVideoMemory);   // above the 4 GB that 32-bit WMI can express
        Assert.Equal(0x8086u, Dxgi.Match(list, @"PCI\VEN_8086&DEV_A7A8", null)!.VendorId);
        Assert.Equal(0x10DEu, Dxgi.Match(list, null, "NVIDIA GeForce RTX 4060 Laptop GPU")!.VendorId);
        Assert.Null(Dxgi.Match(list, @"PCI\VEN_1002&DEV_73FF", "AMD Radeon"));
        Assert.Null(Dxgi.Match(list, @"ROOT\BasicRender\0000", "Microsoft Basic Render Driver"));   // software adapter is never a match
    }

    [Fact] public void CancelledInventoryStopsInsteadOfReturningHalfAResult()
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        Assert.Throws<OperationCanceledException>(() => Inventory.Collect(cts.Token));
    }
}
