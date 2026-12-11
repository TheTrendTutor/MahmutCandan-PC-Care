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
        var i = new HealthInputs { ProtectionActive = false, SignatureAgeDays = 400, FirewallAllOn = false, SecureBoot = false,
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

// ============================ alpha.5: operation engine, journal, WinGet layer, helper protocol ============================

sealed class FakeTool : IUpgradeExecutor, IPackageState
{
    public string Via { get; set; } = "direct";
    public Func<PackageRef, ToolRun> OnUpgrade = _ => new ToolRun(true, false, 0, "", "");
    public Dictionary<string, string?> Versions = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Calls = new();
    public bool UpgradeChangesVersion = true;
    public ToolRun Upgrade(PackageRef p, bool a, bool b, Action<string>? onLine)
    {
        Calls.Add(p.Id + "@" + p.Version + (a ? "+pkgAgree" : ""));
        var run = OnUpgrade(p);
        if (run.Started && !run.TimedOut && run.ExitCode == 0 && UpgradeChangesVersion) Versions[p.Id] = p.Version;
        return run;
    }
    public string? InstalledVersion(PackageRef p) => Versions.TryGetValue(p.Id, out var v) ? v : null;
    public void Dispose() { }
}

public class OperationEngineTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "mcpc-tests-" + Guid.NewGuid().ToString("N"));
    readonly FakeTool _tool = new();
    readonly RunOptions _opt = new();
    public OperationEngineTests() { Directory.CreateDirectory(_dir); Loc.Lang = "en"; _tool.Versions["A.App"] = "1.0"; _tool.Versions["B.App"] = "1.0"; _tool.Versions["C.App"] = "1.0"; }
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    string HistoryFile => Path.Combine(_dir, "history.jsonl");
    OperationEngine Engine(Func<IUpgradeExecutor>? elevated = null, string? path = null) => new(new HistoryStore(path ?? HistoryFile), _tool, () => _tool, elevated);
    static UpdateCandidate C(string id, string cur = "1.0", string next = "2.0") => new(id, id, "winget", cur, next);
    List<Operation> Go(OperationEngine e, params UpdateCandidate[] c) { var (plan, _) = e.Plan(c, _opt); foreach (var o in plan) o.ConsentGiven = true; e.Run(plan, _opt, default); return plan; }

    [Fact] public void SuccessfulUpdateIsVerifiedAndRecorded()
    {
        var e = Engine(); var op = Go(e, C("A.App"))[0];
        Assert.Equal(OpState.Succeeded, op.State); Assert.True(op.Verified); Assert.Equal("2.0", op.ActualState); Assert.Equal("1.0", op.PreviousState);
        Assert.NotNull(op.StartedAt); Assert.NotNull(op.FinishedAt); Assert.False(op.Reversible);
        var saved = new HistoryStore(HistoryFile).Load().Single();
        Assert.Equal(OpState.Succeeded, saved.State); Assert.Equal(op.Id, saved.Id);
    }

    [Fact] public void SuccessCodeButUnchangedVersionIsAFailure()
    {
        _tool.UpgradeChangesVersion = false;
        var op = Go(Engine(), C("A.App"))[0];
        Assert.Equal(OpState.Failed, op.State); Assert.False(op.Verified); Assert.Equal("op.versionUnchanged", op.ErrorKey);
    }

    [Fact] public void SuccessCodeButUnreadableVersionIsUnknownNotSuccess()
    {
        _tool.Versions.Remove("A.App"); _tool.UpgradeChangesVersion = false;
        var op = Go(Engine(), C("A.App"))[0];
        Assert.Equal(OpState.Unknown, op.State); Assert.Null(op.Verified);
    }

    [Theory]
    [InlineData(0x8A150111, OpState.Failed, "wg.inUse")] [InlineData(0x8A150105, OpState.Failed, "wg.diskFull")] [InlineData(0x8A150107, OpState.Failed, "wg.noNetwork")]
    [InlineData(0x8A150041, OpState.Failed, "wg.packageAgreements")] [InlineData(0x8A150014, OpState.Failed, "wg.notFound")] [InlineData(0x8A150010, OpState.Failed, "wg.notApplicableInstaller")]
    [InlineData(0x8A15010C, OpState.Cancelled, "wg.cancelledByUser")] [InlineData(0x8A150045, OpState.Failed, "wg.sourceUnavailable")] [InlineData(0x8A150011, OpState.Failed, "wg.hashMismatch")]
    [InlineData(0x8A150068, OpState.Failed, "wg.pinned")] [InlineData(1603u, OpState.Failed, "wg.failed")]
    public void ToolErrorsBecomeTheRightOutcome(uint code, OpState expected, string key)
    {
        _tool.OnUpgrade = _ => new ToolRun(true, false, unchecked((int)code), "some output", "");
        var op = Go(Engine(), C("A.App"))[0];
        Assert.Equal(expected, op.State); Assert.Equal(key, op.ErrorKey); Assert.Equal(unchecked((int)code), op.ExitCode); Assert.NotEqual(true, op.Verified);
        Assert.True(Loc.Has(key), key);
    }

    [Fact] public void RestartRequiredIsReportedAsSuch()
    {
        _tool.OnUpgrade = p => { _tool.Versions[p.Id] = p.Version; return new ToolRun(true, false, unchecked((int)0x8A150109), "", ""); };
        var op = Go(Engine(), C("A.App"))[0];
        Assert.Equal(OpState.RestartRequired, op.State); Assert.True(op.RestartRequired); Assert.True(op.Verified);
    }

    [Fact] public void ErrorCodeButUpdatedVersionIsPartialSuccess()
    {
        _tool.OnUpgrade = p => { _tool.Versions[p.Id] = p.Version; return new ToolRun(true, false, 3010, "", ""); };
        var op = Go(Engine(), C("A.App"))[0];
        Assert.Equal(OpState.PartiallySucceeded, op.State); Assert.True(op.Verified);
    }

    [Fact] public void OneFailureDoesNotStopTheQueue()
    {
        _tool.OnUpgrade = p => p.Id == "B.App" ? new ToolRun(true, false, unchecked((int)0x8A150111), "", "") : new ToolRun(true, false, 0, "", "");
        var plan = Go(Engine(), C("A.App"), C("B.App"), C("C.App"));
        Assert.Equal(new[] { OpState.Succeeded, OpState.Failed, OpState.Succeeded }, plan.Select(o => o.State));
        Assert.Equal(3, _tool.Calls.Count);
        Assert.Equal(3, new HistoryStore(HistoryFile).Load().Count(o => o.IsTerminal));
    }

    [Fact] public void EachPackageIsUpdatedOnItsOwnToTheChosenVersion()
    {
        Go(Engine(), C("A.App", "1.0", "2.5"), C("B.App", "1.0", "3.1"));
        Assert.Equal(new[] { "A.App@2.5", "B.App@3.1" }, _tool.Calls);
    }

    [Fact] public void NothingRunsWithoutConsent()
    {
        var e = Engine(); var (plan, _) = e.Plan(new[] { C("A.App") }, _opt);
        e.Run(plan, _opt, default);
        Assert.Empty(_tool.Calls); Assert.Equal(OpState.Cancelled, plan[0].State); Assert.Equal("op.noConsent", plan[0].ErrorKey);
        Assert.False(File.Exists(HistoryFile));
    }

    [Fact] public void AFinishedOperationIsNeverRunAgain()
    {
        var e = Engine(); var plan = Go(e, C("A.App"));
        e.Run(plan, _opt, default); e.Run(plan, _opt, default);
        Assert.Single(_tool.Calls); Assert.Equal(OpState.Succeeded, plan[0].State);
    }

    [Fact] public void DuplicatesAndHostileIdsAreRefusedAtPlanning()
    {
        var (plan, refused) = Engine().Plan(new[] { C("A.App"), C("A.App"), C("bad id & calc"), C("--all"), new UpdateCandidate("x", "A.App", "evil", "1", "2"), C("B.App", "1", "2 --override x") }, _opt);
        Assert.Single(plan);
        Assert.Equal(new[] { "duplicate", "invalid-id", "invalid-id", "invalid-source", "invalid-version" }, refused.Select(r => r.reason));
    }

    [Fact] public void CancelStopsWhatHasNotStarted()
    {
        using var cts = new CancellationTokenSource();
        _tool.OnUpgrade = p => { cts.Cancel(); return new ToolRun(true, false, 0, "", ""); };   // cancel arrives while the first package installs
        var e = Engine(); var (plan, _) = e.Plan(new[] { C("A.App"), C("B.App"), C("C.App") }, _opt);
        foreach (var o in plan) o.ConsentGiven = true;
        e.Run(plan, _opt, cts.Token);
        Assert.Equal(OpState.Succeeded, plan[0].State);                       // the running one was allowed to finish
        Assert.All(plan.Skip(1), o => { Assert.Equal(OpState.Cancelled, o.State); Assert.Equal("op.cancelledBeforeStart", o.ErrorKey); });
        Assert.Single(_tool.Calls);
    }

    [Fact] public void IfTheJournalCannotBeWrittenNothingIsStarted()
    {
        var blocker = Path.Combine(_dir, "iamafile"); File.WriteAllText(blocker, "x");
        var e = Engine(path: Path.Combine(blocker, "history.jsonl"));       // parent "folder" is a file: cannot be created
        var plan = Go(e, C("A.App"));
        Assert.Empty(_tool.Calls); Assert.Equal(OpState.Failed, plan[0].State); Assert.Equal("op.historyWrite", plan[0].ErrorKey);
        Assert.Equal("1.0", _tool.Versions["A.App"]);
    }

    [Fact] public void DeclinedElevationCancelsEverythingAndRunsNothing()
    {
        _opt.UseBroker = true;
        var plan = Go(Engine(elevated: () => throw new ElevationDeniedException()), C("A.App"), C("B.App"));
        Assert.Empty(_tool.Calls);
        Assert.All(plan, o => { Assert.Equal(OpState.Cancelled, o.State); Assert.Equal("op.elevationDenied", o.ErrorKey); });
    }

    [Fact] public void HelperThatCannotStartIsAFailureNotAHang()
    {
        _opt.UseBroker = true;
        var plan = Go(Engine(elevated: () => throw new BrokerUnavailableException("nope")), C("A.App"));
        Assert.Equal(OpState.Failed, plan[0].State); Assert.Equal("op.brokerUnavailable", plan[0].ErrorKey); Assert.Empty(_tool.Calls);
    }

    [Fact] public void InstallerThatRefusesElevationIsRetriedWithoutTheHelper()
    {
        _opt.UseBroker = true;
        var elevated = new FakeTool { Via = "broker", OnUpgrade = _ => new ToolRun(true, false, WingetCommand.ProhibitsElevation, "", "") };
        var plan = Go(Engine(elevated: () => elevated), C("A.App"));
        Assert.Single(elevated.Calls); Assert.Single(_tool.Calls);
        Assert.Equal(OpState.Succeeded, plan[0].State); Assert.Equal("direct", plan[0].Via);
    }

    [Fact] public void TimeoutIsUnknownNotFailure()
    {
        _tool.OnUpgrade = _ => new ToolRun(true, true, -1, "", "");
        var op = Go(Engine(), C("A.App"))[0];
        Assert.Equal(OpState.Unknown, op.State); Assert.Equal("op.timeout", op.ErrorKey);
    }

    [Fact] public void MissingToolIsNotSupported()
    {
        _tool.OnUpgrade = _ => new ToolRun(false, false, -1, "", "");
        Assert.Equal(OpState.NotSupported, Go(Engine(), C("A.App"))[0].State);
    }

    [Fact] public void PackageAgreementFlagIsOnlyPassedWhenAccepted()
    {
        Go(Engine(), C("A.App")); _opt.AcceptPackageAgreements = true; Go(Engine(), C("B.App"));
        Assert.Equal(new[] { "A.App@2.0", "B.App@2.0+pkgAgree" }, _tool.Calls);
    }

    [Fact] public void EveryStateAndErrorKeyHasText()
    {
        foreach (var s in Enum.GetNames<OpState>()) Assert.True(Loc.Has("os." + s), s);
        foreach (var k in new[] { "op.unverified", "op.versionUnchanged", "op.errorButUpdated", "op.interrupted", "op.interruptedBeforeStart", "op.interruptedButDone", "op.notPlanned", "op.noConsent", "op.busy", "op.historyWrite", "op.elevationDenied", "op.brokerUnavailable", "op.cancelledBeforeStart", "op.unexpected", "op.rejected", "op.timeout", "op.verified", "op.notReversible", "optype.winget.upgrade" })
            Assert.True(Loc.Has(k), k);
        foreach (var n in Enum.GetNames<Inventory.RebootNeed>()) Assert.True(Loc.Has("reboot." + n), n);
        foreach (var c in HistoryView.Columns) Assert.True(Loc.Has(c), c);
    }

    // ---- journal
    [Fact] public void JournalSurvivesDamagedAndTruncatedLines()
    {
        var store = new HistoryStore(HistoryFile);
        var a = new Operation { Type = "winget.upgrade", Target = "A.App", State = OpState.Succeeded }; var b = new Operation { Type = "winget.upgrade", Target = "B.App", State = OpState.Failed };
        store.Append(a); store.Append(b);
        File.AppendAllText(HistoryFile, "{\"Id\":\"broken\",\"State\":\"Succeeded\"}\tDEADBEEF0000\n");   // wrong checksum
        File.AppendAllText(HistoryFile, "{\"Id\":\"trunc");                                               // power cut mid-line
        var again = new HistoryStore(HistoryFile); var list = again.Load();
        Assert.Equal(new[] { a.Id, b.Id }, list.Select(o => o.Id)); Assert.Equal(2, again.DamagedLines);
    }

    [Fact] public void LatestStateOfAnOperationWins()
    {
        var store = new HistoryStore(HistoryFile); var op = new Operation { Target = "A.App", State = OpState.Queued };
        store.Append(op); op.State = OpState.Installing; store.Append(op); op.State = OpState.Succeeded; store.Append(op);
        Assert.Equal(OpState.Succeeded, new HistoryStore(HistoryFile).Load().Single().State);
    }

    [Fact] public void InterruptedOperationsAreMarkedAndNeverRerun()
    {
        var store = new HistoryStore(HistoryFile);
        var notStarted = new Operation { Type = "winget.upgrade", Target = "A.App", State = OpState.Queued };
        var midway = new Operation { Type = "winget.upgrade", Target = "B.App", State = OpState.Installing, StartedAt = DateTime.UtcNow, PreviousState = "1.0", DesiredState = "2.0" };
        var midwayDone = new Operation { Type = "winget.upgrade", Target = "C.App", State = OpState.Installing, StartedAt = DateTime.UtcNow, PreviousState = "1.0", DesiredState = "2.0" };
        var done = new Operation { Type = "winget.upgrade", Target = "D.App", State = OpState.Succeeded };
        foreach (var o in new[] { notStarted, midway, midwayDone, done }) store.Append(o);
        var fixedOps = new HistoryStore(HistoryFile).RecoverInterrupted(o => o.Target == "C.App" ? (OpState.Succeeded, true, "2.0") : (OpState.Unknown, null, null));
        Assert.Equal(3, fixedOps.Count);
        var now = new HistoryStore(HistoryFile).Load().ToDictionary(o => o.Target);
        Assert.Equal(OpState.Cancelled, now["A.App"].State); Assert.Equal(OpState.Unknown, now["B.App"].State); Assert.Equal("op.interrupted", now["B.App"].ErrorKey);
        Assert.Equal(OpState.Succeeded, now["C.App"].State); Assert.Equal("op.interruptedButDone", now["C.App"].ErrorKey);
        Assert.Equal(OpState.Succeeded, now["D.App"].State);
        Assert.Empty(_tool.Calls);
        Assert.Empty(new HistoryStore(HistoryFile).RecoverInterrupted());   // second start: nothing left to fix
    }

    [Fact] public void HistoryTableListsNewestFirstWithoutSecrets()
    {
        Go(Engine(), C("A.App")); _tool.UpgradeChangesVersion = false; Go(Engine(), C("B.App"));
        var t = HistoryView.Build(new HistoryStore(HistoryFile));
        Assert.Equal(2, t.Rows.Count); Assert.Equal("B.App", t.Rows[0][2]); Assert.Equal("Failed", t.Rows[0][5]); Assert.Equal("Succeeded", t.Rows[1][5]);
        Assert.All(t.Rows, row => Assert.Equal(HistoryView.Columns.Length, row.Length));
        var raw = File.ReadAllText(HistoryFile);
        Assert.DoesNotContain(Environment.UserName, raw, StringComparison.OrdinalIgnoreCase);
    }
}

public class WingetLayerTests
{
    [Theory]
    [InlineData("Git.Git", true)] [InlineData("Microsoft.VisualStudioCode", true)] [InlineData("9NKSQGP7F2NH", true)] [InlineData("Notepad++.Notepad++", true)]
    [InlineData("", false)] [InlineData("a", false)] [InlineData("Git.Git & calc", false)] [InlineData("--all", false)] [InlineData("-x.y", false)] [InlineData("a..b", false)]
    [InlineData("Git.Git\"", false)] [InlineData("Git.Git;calc", false)] [InlineData("Git/Git", false)] [InlineData("Git\\Git", false)] [InlineData("Gıt.Gıt", false)] [InlineData("a b", false)]
    public void PackageIdValidation(string id, bool ok) => Assert.Equal(ok, WingetCommand.IsValidId(id));

    [Fact] public void UpgradeCommandIsExactAndNeverBulk()
    {
        var a = WingetCommand.UpgradeArgs(new PackageRef("Git.Git", "winget", "2.47.1"), false, false)!;
        Assert.Equal(new[] { "upgrade", "--id", "Git.Git", "--exact", "--source", "winget", "--version", "2.47.1", "--silent", "--disable-interactivity" }, a);
        Assert.DoesNotContain("--all", a); Assert.DoesNotContain("--accept-package-agreements", a); Assert.DoesNotContain("--accept-source-agreements", a);
        var b = WingetCommand.UpgradeArgs(new PackageRef("Git.Git", "msstore", null), true, true)!;
        Assert.Contains("--accept-package-agreements", b); Assert.Contains("--accept-source-agreements", b); Assert.DoesNotContain("--version", b);
        Assert.Null(WingetCommand.UpgradeArgs(new PackageRef("Git.Git", "winget", "1 --x"), false, false));
        Assert.Null(WingetCommand.UpgradeArgs(new PackageRef("Git.Git", "other", null), false, false));
    }

    [Fact] public void InstalledVersionIsReadWithoutDependingOnTheHeaderLanguage()
    {
        var en = "Name  Id       Version  Available Source\n-----------------------------------------\nGit   Git.Git  2.47.1   2.48.0    winget\n";
        var tr = "Ad    Kimlik   Sürüm    Mevcut    Kaynak\n-----------------------------------------\nGit   Git.Git  2.48.0             winget\n";
        Assert.Equal("2.47.1", WingetCommand.InstalledVersionFromList(en, "Git.Git"));
        Assert.Equal("2.48.0", WingetCommand.InstalledVersionFromList(tr, "Git.Git"));
        Assert.Null(WingetCommand.InstalledVersionFromList("No installed package found matching input criteria.", "Git.Git"));
        Assert.Equal("4.5.0", WingetCommand.InstalledVersionFromList("App  Vendor.App  < 4.5.0  5.0  winget", "Vendor.App"));
    }

    [Fact] public void ProgressPhasesComeFromLanguageIndependentSignals()
    {
        Assert.Equal(OpState.Downloading, WingetProgress.Phase("Downloading https://example.org/setup.exe", OpState.Installing));
        Assert.Equal(OpState.Downloading, WingetProgress.Phase("İndiriliyor https://example.org/setup.exe", OpState.Queued));
        Assert.Null(WingetProgress.Phase("  ██████▒▒▒▒  1.2 MB / 3.4 MB", OpState.Downloading));
        Assert.Equal(OpState.Installing, WingetProgress.Phase("Paket yüklemesi başlatılıyor...", OpState.Downloading));
        Assert.Null(WingetProgress.Phase("", OpState.Downloading));
    }

    [Theory]
    [InlineData(Inventory.RebootNeed.WindowsUpdate, true, false, false, false)] [InlineData(Inventory.RebootNeed.WindowsUpdate, false, true, true, true)]
    [InlineData(Inventory.RebootNeed.Installation, false, false, true, true)] [InlineData(Inventory.RebootNeed.FileOperationsOnly, false, false, false, true)]
    [InlineData(Inventory.RebootNeed.None, false, false, false, false)]
    public void RestartReasonsAreClassified(Inventory.RebootNeed expected, bool wu, bool cbs, bool installer, bool files) =>
        Assert.Equal(expected, Inventory.Classify(new Inventory.RebootIndicators(wu, cbs, installer, files)));

    [Fact] public void RestartUnknownWhenNothingCouldBeRead()
    {
        Assert.Equal(Inventory.RebootNeed.Unknown, Inventory.Classify(new Inventory.RebootIndicators(null, null, null, true)));
        Assert.Equal(Inventory.RebootNeed.None, Inventory.Classify(new Inventory.RebootIndicators(false, null, false, null)));
        Assert.NotEqual(Inventory.RebootNeed.Unknown, Inventory.Classify(Inventory.ReadRebootIndicators()));   // readable on a normal machine
    }
}

public class BrokerProtocolTests
{
    sealed class CountingRunner : IWingetRunner
    {
        public List<string[]> Runs = new();
        public ToolRun Run(string[] args, int timeoutSeconds, Action<string>? onLine) { Runs.Add(args); onLine?.Invoke("line"); return new ToolRun(true, false, 0, "done", ""); }
    }
    readonly CountingRunner _runner = new();
    long _seq;
    BrokerMsg Req(string op, Dictionary<string, string>? args = null, string? id = null, long? seq = null) =>
        new() { Kind = "request", Seq = seq ?? ++_seq, RequestId = id ?? Guid.NewGuid().ToString("N"), Op = op, Args = args ?? new() };
    static Dictionary<string, string> Up(string id, string source = "winget") => new() { ["id"] = id, ["source"] = source };

    [Fact] public void OnlyTypedValidatedRequestsReachTheTool()
    {
        var b = new BrokerLogic(_runner);
        var hostile = new (BrokerMsg msg, string reject)[]
        {
            (Req("shell.run", new() { ["cmd"] = "calc.exe" }), "unknown-operation"),
            (Req("powershell", new() { ["script"] = "iex ..." }), "unknown-operation"),
            (Req("winget.upgrade", Up("Git.Git & calc.exe")), "invalid-id"),
            (Req("winget.upgrade", Up("--all")), "invalid-id"),
            (Req("winget.upgrade", Up("Git.Git", "https://evil")), "invalid-source"),
            (Req("winget.upgrade", new() { ["id"] = "Git.Git", ["source"] = "winget", ["version"] = "1 --override /x" }), "invalid-version"),
            (Req("winget.upgrade", new() { ["id"] = "Git.Git", ["source"] = "winget", ["override"] = "/x" }), "unexpected-arguments"),
            (Req("winget.upgrade", new() { ["id"] = "Git.Git" }), "missing-arguments"),
            (Req("winget.upgrade", new() { ["id"] = "Git.Git", ["source"] = "winget", ["acceptPackageAgreements"] = "1" }), "invalid-flag"),
            (Req("ping", new() { ["x"] = "y" }), "unexpected-arguments"),
            (Req("ping", null, "short"), "invalid-request-id"),
            (new BrokerMsg { Kind = "result", Seq = ++_seq, RequestId = Guid.NewGuid().ToString("N"), Op = "ping" }, "not-a-request"),
        };
        foreach (var (msg, reject) in hostile) { var res = b.Handle(msg); Assert.False(res.Accepted, msg.Op); Assert.Equal(reject, res.Reject); }
        Assert.Empty(_runner.Runs);
        var ok = b.Handle(Req("winget.upgrade", new() { ["id"] = "Git.Git", ["source"] = "winget", ["version"] = "2.0", ["acceptPackageAgreements"] = "true" }));
        Assert.True(ok.Accepted); Assert.True(ok.Started); Assert.Single(_runner.Runs);
        Assert.Equal(new[] { "upgrade", "--id", "Git.Git", "--exact", "--source", "winget", "--version", "2.0", "--silent", "--disable-interactivity", "--accept-package-agreements" }, _runner.Runs[0]);
    }

    [Fact] public void ReplayedRequestsAreRefused()
    {
        var b = new BrokerLogic(_runner); var id = Guid.NewGuid().ToString("N");
        Assert.True(b.Handle(Req("ping", null, id, 10)).Accepted);
        Assert.Equal("replayed-request", b.Handle(Req("ping", null, id, 11)).Reject);
        Assert.Equal("replayed-sequence", b.Handle(Req("ping", null, null, 10)).Reject);
        Assert.Equal("replayed-sequence", b.Handle(Req("ping", null, null, 3)).Reject);
        Assert.True(b.Handle(Req("ping", null, null, 12)).Accepted);
    }

    [Fact] public void SessionHasARequestLimit()
    {
        var b = new BrokerLogic(_runner);
        for (int i = 0; i < BrokerProtocol.MaxRequestsPerSession; i++) Assert.True(b.Handle(Req("ping")).Accepted);
        Assert.Equal("session-limit", b.Handle(Req("ping")).Reject);
    }

    [Fact] public void FramesAreSizeLimitedBeforeAnythingIsRead()
    {
        var ms = new MemoryStream();
        BrokerProtocol.Write(ms, Req("ping")); ms.Position = 0;
        Assert.Equal("ping", BrokerProtocol.Read(ms)!.Op);
        Assert.Null(BrokerProtocol.Read(new MemoryStream()));                                            // clean close
        Assert.Throws<BrokerProtocolException>(() => BrokerProtocol.Read(new MemoryStream(BitConverter.GetBytes(BrokerProtocol.MaxMessageBytes + 1))));
        Assert.Throws<BrokerProtocolException>(() => BrokerProtocol.Read(new MemoryStream(BitConverter.GetBytes(-5))));
        Assert.Throws<BrokerProtocolException>(() => BrokerProtocol.Read(new MemoryStream(BitConverter.GetBytes(100).Concat(new byte[10]).ToArray())));   // truncated body
        Assert.Throws<BrokerProtocolException>(() => BrokerProtocol.Read(new MemoryStream(BitConverter.GetBytes(3).Concat("abc"u8.ToArray()).ToArray())));   // not JSON
        Assert.Throws<BrokerProtocolException>(() => BrokerProtocol.Write(new MemoryStream(), new BrokerMsg { Text = new string('x', BrokerProtocol.MaxMessageBytes) }));
    }

    [Fact] public void DeclinedConsentPromptIsRecognised() { Assert.True(BrokerSession.IsElevationDenied(1223)); Assert.False(BrokerSession.IsElevationDenied(2)); }
}

public class IsolationTests
{
    [Fact] public void BreakerDisablesAfterTwoHangsAndRecoversAfterCooldown()
    {
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var b = new ProviderBreaker(() => now);
        b.ReportHang("gpu"); Assert.Empty(b.Disabled());
        b.ReportHang("gpu"); Assert.Equal(new[] { "gpu" }, b.Disabled());
        now += ProviderBreaker.Cooldown - TimeSpan.FromSeconds(1); Assert.Single(b.Disabled());
        now += TimeSpan.FromSeconds(2); Assert.Empty(b.Disabled());                 // tried again after the cooldown
        b.ReportHang("gpu"); Assert.Empty(b.Disabled());                            // starts counting from zero
        b.ReportHang("cpu"); b.ReportSuccess(new[] { "cpu" }); b.ReportHang("cpu"); Assert.Empty(b.Disabled());   // a success in between resets
    }

    [Fact] public void AnalysisResultSurvivesSerialisation()
    {
        Loc.Lang = "en";
        var p = new AnalysisPayload { Inputs = new HealthInputs { ProtectionActive = true, FirewallAllOn = null, MinFreePercent = 42, HasBattery = false } };
        p.Snapshot.Model = "Test PC"; p.Snapshot.RamBytes = 16UL << 30; p.Snapshot.Gpus.Add("GPU A");
        var sec = new InfoSection("cpu", "Processor"); sec.Add("Model", "X"); sec.Add("TPM", null, whenMissing: InfoState.AccessDenied); sec.Add("Serial", "123", sensitive: true);
        p.Snapshot.Sections.Add(sec);
        var back = AnalysisWorker.Deserialize(AnalysisWorker.Serialize(p))!;
        Assert.Equal("Test PC", back.Snapshot.Model); Assert.Equal(16UL << 30, back.Snapshot.RamBytes); Assert.Equal(new[] { "GPU A" }, back.Snapshot.Gpus);
        var s2 = back.Snapshot.Sections.Single(); Assert.Equal("cpu", s2.Key); Assert.Equal("Processor", s2.Title); Assert.Equal(3, s2.Items.Count);
        Assert.Equal(InfoState.AccessDenied, s2.Items[1].State); Assert.Null(s2.Items[1].Value); Assert.True(s2.Items[2].Sensitive);
        Assert.True(back.Inputs.ProtectionActive); Assert.Null(back.Inputs.FirewallAllOn); Assert.Equal(42, back.Inputs.MinFreePercent); Assert.False(back.Inputs.HasBattery);
    }

    [Fact] public void SkippedSectionsAreNotRead()
    {
        var seen = new List<string>();
        var snap = Inventory.Collect(default, seen.Add, new HashSet<string> { "gpu", "network" });
        Assert.DoesNotContain("gpu", seen); Assert.DoesNotContain("network", seen); Assert.Contains("cpu", seen);
        Assert.DoesNotContain(snap.Sections, s => s.Key is "gpu" or "network");
        var h = new List<string>(); HealthCollector.Collect(h.Add, new HashSet<string> { "h.events" });
        Assert.Equal(HealthCollector.StepNames.Length - 1, h.Count); Assert.DoesNotContain("h.events", h);
    }

    [Fact] public void WmiQueriesAreLimitedToThreeAtATime()
    {
        try
        {
            Wmi.ResetPeak();
            Wmi.TestProvider = (_, _) => { Thread.Sleep(150); return (new List<Dictionary<string, object?>>(), WmiStatus.Ok); };
            Parallel.For(0, 12, new ParallelOptions { MaxDegreeOfParallelism = 12 }, i => { Wmi.Query("root\\x", "Y", null, out WmiStatus st); });
            Assert.InRange(Wmi.PeakConcurrency, 1, Wmi.MaxConcurrentQueries);
        }
        finally { Wmi.TestProvider = null; }
    }

    [Fact] public void ASlowProviderGivesTimeoutNotAnEmptyAnswer()
    {
        try
        {
            Wmi.TestProvider = (_, _) => (null, WmiStatus.Timeout);
            Assert.Null(Wmi.Query("root\\x", "Y", null, out var st)); Assert.Equal(WmiStatus.Timeout, st);
        }
        finally { Wmi.TestProvider = null; }
    }
}


// ============================ alpha.5.1: found on real hardware + licence, startup, crash history ============================
public class RealHardwareFixTests
{
    public RealHardwareFixTests() { Loc.Lang = "en"; }

    [Theory]
    [InlineData("Not Applicable", true)] [InlineData("To be filled by O.E.M.", true)] [InlineData("Default string", true)] [InlineData("", true)] [InlineData(null, true)]
    [InlineData("ABRA A7 V15.4", false)] [InlineData("MONSTER", false)]
    public void FirmwarePlaceholdersAreNotShownAsValues(string? v, bool placeholder) => Assert.Equal(placeholder, Inventory.IsPlaceholder(v));

    [Fact] public void RunningHypervisorMeansVirtualisationIsOn()
    {
        Assert.Equal("Yes (in use by the hypervisor)", Inventory.VirtualizationText(false, true));   // seen on a real laptop: firmware flag "No" while the hypervisor ran
        Assert.Equal("No", Inventory.VirtualizationText(false, false));
        Assert.Equal("Yes", Inventory.VirtualizationText(true, false));
        Assert.Equal("Unknown", Inventory.VirtualizationText(null, null));
    }

    [Theory]
    [InlineData("\\\\PC\\root\\cimv2:Win32_LogicalDisk.DeviceID=\"C:\"", "C:")] [InlineData("Win32_LogicalDisk.DeviceID=\"d:\"", "D:")] [InlineData("something else", null)] [InlineData(null, null)]
    public void DriveLetterIsReadFromAPartitionLink(string? reference, string? letter) => Assert.Equal(letter, Inventory.LetterFromReference(reference));

    [Fact] public void PhysicalVolumesAreFoundOnARealMachine()
    {
        var set = Inventory.PhysicalVolumeLetters();
        if (set is null) return;                      // association not available: everything is treated as physical
        Assert.Contains(Path.GetPathRoot(Environment.SystemDirectory)![..2].ToUpperInvariant(), set);
    }

    [Fact] public void ActivePowerPlanIsReadableWithoutAdministratorRights() => Assert.False(string.IsNullOrWhiteSpace(Modules.ActivePowerPlan(out _)));

    // ---- Windows licence
    static WindowsLicence L(int? status, string? desc, GenuineState g, long? grace = 0, string? kms = null) => new(status, desc, "ABCDE", grace, g, true, kms, "Windows");

    [Theory]
    [InlineData("Windows(R) Operating System, OEM_DM channel", LicenceChannel.OemDigital)] [InlineData("Windows(R) Operating System, RETAIL channel", LicenceChannel.Retail)]
    [InlineData("Windows(R) Operating System, VOLUME_KMSCLIENT channel", LicenceChannel.VolumeKmsClient)] [InlineData("Windows(R) Operating System, VOLUME_MAK channel", LicenceChannel.VolumeMak)]
    [InlineData("Windows(R) Operating System, OEM_SLP channel", LicenceChannel.OemSlp)] [InlineData("something new", LicenceChannel.Other)] [InlineData(null, LicenceChannel.Unknown)]
    public void LicenceChannelIsReadFromWindowsDescription(string? d, LicenceChannel expected) => Assert.Equal(expected, Licensing.Channel(d));

    [Fact] public void LicenceVerdicts()
    {
        Assert.Equal(LicenceVerdict.Genuine, Licensing.Assess(L(1, "OEM_DM channel", GenuineState.Genuine)));
        Assert.Equal(LicenceVerdict.Genuine, Licensing.Assess(L(1, "RETAIL channel", GenuineState.Genuine)));
        Assert.Equal(LicenceVerdict.GenuineVolume, Licensing.Assess(L(1, "VOLUME_KMSCLIENT channel", GenuineState.Genuine, 250000, "kms.example")));
        Assert.Equal(LicenceVerdict.NotActivated, Licensing.Assess(L(0, "RETAIL channel", GenuineState.InvalidLicense == GenuineState.Genuine ? GenuineState.Genuine : GenuineState.Unknown)));
        Assert.Equal(LicenceVerdict.NotActivated, Licensing.Assess(L(5, "RETAIL channel", GenuineState.Unknown)));
        Assert.Equal(LicenceVerdict.Grace, Licensing.Assess(L(2, "RETAIL channel", GenuineState.Unknown, 40000)));
        Assert.Equal(LicenceVerdict.NotGenuine, Licensing.Assess(L(4, "RETAIL channel", GenuineState.Unknown)));
        // Windows' own "tampered / invalid" wins even when the status says activated
        Assert.Equal(LicenceVerdict.NotGenuine, Licensing.Assess(L(1, "RETAIL channel", GenuineState.Tampered)));
        Assert.Equal(LicenceVerdict.NotGenuine, Licensing.Assess(L(1, "OEM_DM channel", GenuineState.InvalidLicense)));
        // activated but Windows did not confirm "genuine": no verdict is invented
        Assert.Equal(LicenceVerdict.Unknown, Licensing.Assess(L(1, "RETAIL channel", GenuineState.Unknown)));
        Assert.Equal(LicenceVerdict.Unknown, Licensing.Assess(L(null, null, GenuineState.Unknown)));
    }

    [Theory] [InlineData("127.0.0.1", true)] [InlineData("127.0.0.2", true)] [InlineData("localhost", true)] [InlineData("kms.contoso.com", false)] [InlineData(null, false)]
    public void LocalKmsServerIsRecognised(string? host, bool local) => Assert.Equal(local, Licensing.IsLoopbackHost(host));

    [Fact] public void LicenceSectionNeverContainsAFullKeyAndHasTextForEverything()
    {
        var sec = Licensing.Section(out _);
        Assert.NotEmpty(sec.Items);
        Assert.DoesNotContain(sec.Items, i => i.Value is not null && System.Text.RegularExpressions.Regex.IsMatch(i.Value, @"[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}-[A-Z0-9]{5}"));
        foreach (var v in Enum.GetNames<LicenceVerdict>().Where(v => v != "Unknown")) Assert.True(Loc.Has("lic." + v), v);
        foreach (var c in Enum.GetNames<LicenceChannel>().Where(c => c != "Unknown")) Assert.True(Loc.Has("ch." + c), c);
        foreach (var g in Enum.GetNames<GenuineState>().Where(g => g != "Unknown")) Assert.True(Loc.Has("gen." + g), g);
        for (int i = 0; i <= 6; i++) Assert.True(Loc.Has("licst." + i));
    }

    [Fact] public void NotActivatedWindowsLowersTheSecurityScoreOnlyWhenKnown()
    {
        var a = new HealthInputs { ProtectionActive = true, FirewallAllOn = true, SecureBoot = true };
        Assert.Equal(new Coverage(3, 3), HealthEngine.Score(a).SecurityCoverage);          // unreadable licence is simply not counted
        a.WindowsActivated = true; var ok = HealthEngine.Score(a); Assert.Equal(100, ok.Security); Assert.Equal(new Coverage(4, 4), ok.SecurityCoverage);
        a.WindowsActivated = false; var bad = HealthEngine.Score(a); Assert.Equal(85, bad.Security); Assert.Contains(bad.Findings, f => f.Severity == Severity.Warning && f.Area == "security");
    }

    // ---- crash history
    [Theory]
    [InlineData("0x0000003b (0x00000000c0000005, 0xfffff8017a6e1a20, 0xffffc10b7a3f6f20, 0x0000000000000000)", 0x3Bu)] [InlineData("0x00000124", 0x124u)] [InlineData("59", 59u)]
    public void StopCodeIsParsed(string text, uint code) => Assert.Equal(code, BugCheck.Parse(text));
    [Fact] public void GarbageIsNotAStopCode() { Assert.Null(BugCheck.Parse("")); Assert.Null(BugCheck.Parse(null)); Assert.Null(BugCheck.Parse("hello")); }

    [Fact] public void KnownStopCodesHaveNameAndHint()
    {
        Assert.Equal("0x3B SYSTEM_SERVICE_EXCEPTION", BugCheck.Format(0x3B)); Assert.Equal("driver", BugCheck.Area(0x3B));
        Assert.Equal("hardware", BugCheck.Area(0x124)); Assert.Equal("gpu", BugCheck.Area(0x116)); Assert.Equal("", BugCheck.Area(0xDEAD)); Assert.Equal("0xDEAD", BugCheck.Format(0xDEAD));
        foreach (var area in new[] { "driver", "memory", "disk", "gpu", "hardware", "system", "unknown" }) Assert.True(Loc.Has("stab.area." + area), area);
    }

    [Fact] public void CrashHistoryReadsTheSystemLog()
    {
        var r = StabilityHistory.Scan();
        Assert.NotEqual(OpStatus.Failed, r.Status);
        Assert.All(r.Rows, row => Assert.Equal(StabilityHistory.Columns.Length, row.Length));
        foreach (var c in StabilityHistory.Columns) Assert.True(Loc.Has(c), c);
    }

    // ---- startup apps
    [Theory]
    [InlineData(new byte[] { 2, 0, 0, 0 }, true)] [InlineData(new byte[] { 3, 0, 0, 0 }, false)] [InlineData(new byte[] { 6, 0 }, true)] [InlineData(new byte[] { 7 }, false)] [InlineData(new byte[0], true)] [InlineData(null, true)]
    public void TaskManagerOnOffStateIsDecoded(byte[]? value, bool enabled) => Assert.Equal(enabled, StartupItems.IsEnabled(value));

    [Fact] public void StartupListHasConsistentColumns()
    {
        var r = StartupItems.Scan();
        Assert.NotEqual(OpStatus.Failed, r.Status);
        Assert.All(r.Rows, row => Assert.Equal(StartupItems.Columns.Length, row.Length));
        foreach (var c in StartupItems.Columns) Assert.True(Loc.Has(c), c);
    }
}
