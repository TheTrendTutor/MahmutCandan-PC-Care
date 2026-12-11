namespace PcCare.Core;

/// <summary>The nine states every operation in the product reports. "Started" is never shown as "Succeeded".</summary>
public enum OpStatus { Pending, Running, Succeeded, PartiallySucceeded, Failed, Cancelled, RestartRequired, NotSupported, Unknown }

/// <summary>Why a value is missing. Missing data is never shown as zero, healthy or "no".</summary>
public enum InfoState { Known, Unknown, AccessDenied, NotSupported }

/// <summary>One line of an inventory or status card.</summary>
public sealed record InfoItem(string Label, string? Value, bool Sensitive = false, InfoState State = InfoState.Known)
{
    public bool IsKnown => Value is not null;
    /// <summary>Text to show: the value, or the reason it is missing.</summary>
    public string Display => Value ?? State switch
    {
        InfoState.AccessDenied => Loc.T("state.denied"),
        InfoState.NotSupported => Loc.T("notSupported"),
        _ => Loc.T("unknown")
    };
}

public sealed class InfoSection
{
    public string Key { get; }
    public string Title { get; }
    public List<InfoItem> Items { get; } = new();
    public InfoSection(string key, string title) { Key = key; Title = title; }

    public void Add(string label, string? value, bool sensitive = false, InfoState whenMissing = InfoState.Unknown)
    {
        var v = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        Items.Add(new InfoItem(label, v, sensitive, v is null ? whenMissing : InfoState.Known));
    }
}

/// <summary>Headline facts used by the dashboard.</summary>
public sealed class Snapshot
{
    public string? Model { get; set; }
    public string? DeviceType { get; set; }
    public string? Cpu { get; set; }
    public List<string> Gpus { get; } = new();
    public ulong? RamBytes { get; set; }
    public ulong? StorageBytes { get; set; }
    public string? Os { get; set; }
    public bool HasBattery { get; set; }
    public DateTime TakenAt { get; set; } = DateTime.Now;
    public List<InfoSection> Sections { get; } = new();
}

/// <summary>A scanned table (drivers, programs, updates) with the time and outcome of the scan.</summary>
public sealed class TableResult
{
    public List<string[]> Rows { get; } = new();
    public List<string> Notes { get; } = new();
    public OpStatus Status { get; set; } = OpStatus.Succeeded;
    public DateTime ScannedAt { get; set; } = DateTime.Now;
}
