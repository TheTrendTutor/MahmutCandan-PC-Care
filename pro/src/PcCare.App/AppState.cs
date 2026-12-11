using PcCare.Core;

namespace PcCare.App;

/// <summary>Result of the last read-only analysis, shared by all pages.</summary>
public sealed class AppState
{
    public const int TimeLimitSeconds = 150;
    public Snapshot? Snapshot { get; private set; }
    public HealthResult? Health { get; private set; }
    public DateTime? AnalysedAt { get; private set; }
    public bool Busy { get; private set; }
    /// <summary>Why the last analysis did not finish (null when it did). Earlier results stay visible.</summary>
    public string? LastError { get; private set; }
    public event Action? Changed;
    /// <summary>Number of pages currently listening; used by the leak test.</summary>
    public int SubscriberCount => Changed?.GetInvocationList().Length ?? 0;
    CancellationTokenSource? _cts;

    public void Cancel() { try { _cts?.Cancel(); } catch { } }

    void Raise()
    {
        if (Changed is null) return;
        foreach (var h in Changed.GetInvocationList())
            try { ((Action)h)(); } catch { /* one broken listener must not stop the others */ }
    }

    /// <summary>Smart analysis: reads the system, changes nothing. Never throws; failures end up in LastError.</summary>
    public async Task AnalyseAsync()
    {
        if (Busy) return;
        Busy = true; LastError = null; Raise();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        try
        {
            var work = Task.Run(() =>
            {
                var s = Inventory.Collect(ct);
                ct.ThrowIfCancellationRequested();
                var h = HealthEngine.Score(HealthCollector.Collect());
                return (s, h);
            }, ct);
            var first = await Task.WhenAny(work, Task.Delay(TimeSpan.FromSeconds(TimeLimitSeconds)));
            if (first != work)
            {
                // Total time limit: stop waiting, ask the work to stop, and make sure its eventual error is observed.
                _cts.Cancel();
                _ = work.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                LastError = Loc.T("home.timeout");
            }
            else
            {
                var (snap, health) = await work;
                Snapshot = snap; Health = health; AnalysedAt = DateTime.Now;
            }
        }
        catch (OperationCanceledException) { LastError = Loc.T("st.Cancelled"); }
        catch (Exception ex) { LastError = $"{Loc.T("home.failed")}: {ex.Message}"; }
        finally { Busy = false; Raise(); }
    }
}
