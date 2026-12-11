using PcCare.Core;

namespace PcCare.App;

/// <summary>Result of the last read-only analysis, shared by all pages.</summary>
public sealed class AppState
{
    public Snapshot? Snapshot { get; private set; }
    public HealthResult? Health { get; private set; }
    public DateTime? AnalysedAt { get; private set; }
    public bool Busy { get; private set; }
    public event Action? Changed;

    /// <summary>Smart analysis: reads the system, changes nothing.</summary>
    public async Task AnalyseAsync()
    {
        if (Busy) return;
        Busy = true; Changed?.Invoke();
        try
        {
            var (snap, health) = await Task.Run(() =>
            {
                var s = Inventory.Collect();
                var h = HealthEngine.Score(HealthCollector.Collect());
                return (s, h);
            });
            Snapshot = snap; Health = health; AnalysedAt = DateTime.Now;
        }
        finally { Busy = false; Changed?.Invoke(); }
    }
}
