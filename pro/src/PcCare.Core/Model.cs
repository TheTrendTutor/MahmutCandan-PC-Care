namespace PcCare.Core;

/// <summary>The nine states every operation in the product reports. "Started" is never shown as "Succeeded".</summary>
public enum OpStatus { Pending, Running, Succeeded, PartiallySucceeded, Failed, Cancelled, RestartRequired, NotSupported, Unknown }

/// <summary>One line of the hardware/system inventory. A null value means "could not be read" and is shown as Unknown.</summary>
public sealed record InfoItem(string Label, string? Value, bool Sensitive = false);

public sealed class InfoSection
{
    public string Key { get; }
    public string Title { get; }
    public List<InfoItem> Items { get; } = new();
    public InfoSection(string key, string title) { Key = key; Title = title; }
    public void Add(string label, string? value, bool sensitive = false) =>
        Items.Add(new InfoItem(label, string.IsNullOrWhiteSpace(value) ? null : value.Trim(), sensitive));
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
