namespace PcCare.Core;

/// <summary>The nine states every operation in the product reports. "Started" is never shown as "Succeeded".</summary>
public enum OpStatus { Pending, Running, Succeeded, PartiallySucceeded, Failed, Cancelled, RestartRequired, NotSupported, Unknown }

/// <summary>Why a value is missing. Missing data is never shown as zero, healthy or "no".</summary>
public enum InfoState { Known, Unknown, AccessDenied, NotSupported }

/// <summary>One line of an inventory or status card.</summary>
public sealed record InfoItem(string Label, string? Value, bool Sensitive = false, InfoState State = InfoState.Known)
{
    [System.Text.Json.Serialization.JsonIgnore] public bool IsKnown => Value is not null;
    /// <summary>Text to show: the value, or the reason it is missing.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string Display => Value ?? State switch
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
    public List<InfoItem> Items { get; set; } = new();   // settable so a section can cross the worker process boundary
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

/// <summary>Outcome of one data source inside a scan (for example WinGet, Windows Update).</summary>
public sealed record SourceStatus(string Name, OpStatus Status, string Message);

/// <summary>A scanned table (drivers, programs, updates) with the time and outcome of the scan.</summary>
public sealed class TableResult
{
    public List<string[]> Rows { get; } = new();
    /// <summary>Parallel to Rows: a stable identity for the row (package id, update id + revision) or empty.</summary>
    public List<string> RowIds { get; } = new();
    public List<string> Notes { get; } = new();
    /// <summary>Per-source outcome. "Found nothing" and "could not ask" are different statuses.</summary>
    public List<SourceStatus> Sources { get; } = new();
    public OpStatus Status { get; set; } = OpStatus.Succeeded;
    public DateTime ScannedAt { get; set; } = DateTime.Now;

    public void AddRow(string id, params string[] cells) { Rows.Add(cells); RowIds.Add(id); }

    /// <summary>Overall status from the sources: all good, some failed, or nothing could be asked.</summary>
    public static OpStatus Combine(IReadOnlyCollection<SourceStatus> sources)
    {
        if (sources.Count == 0) return OpStatus.Unknown;
        int ok = sources.Count(s => s.Status == OpStatus.Succeeded);
        if (ok == sources.Count) return OpStatus.Succeeded;
        if (ok > 0 || sources.Any(s => s.Status == OpStatus.PartiallySucceeded)) return OpStatus.PartiallySucceeded;
        return sources.All(s => s.Status == OpStatus.NotSupported) ? OpStatus.NotSupported : OpStatus.Failed;
    }
}
