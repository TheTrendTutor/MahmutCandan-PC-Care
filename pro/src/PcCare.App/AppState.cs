using PcCare.Core;

namespace PcCare.App;

/// <summary>Result of the last read-only analysis, shared by all pages.</summary>
public sealed class AppState
{
    public const int TimeLimitSeconds = 90;
    public Snapshot? Snapshot { get; private set; }
    public HealthResult? Health { get; private set; }
    public DateTime? AnalysedAt { get; private set; }
    public bool Busy { get; private set; }
    /// <summary>Why the last analysis did not finish (null when it did). Earlier results stay visible.</summary>
    public string? LastError { get; private set; }
    /// <summary>Sections left out of the last analysis because they hung repeatedly.</summary>
    public IReadOnlyCollection<string> Skipped { get; private set; } = Array.Empty<string>();
    /// <summary>False when the isolated worker could not be used and the analysis ran inside this process.</summary>
    public bool Isolated { get; private set; } = true;
    public ProviderBreaker Breaker { get; } = new();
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

    /// <summary>Smart analysis: reads the system, changes nothing. Never throws; failures end up in LastError.
    /// The reading happens in a separate worker process, so a Windows query that never answers can really be stopped.</summary>
    public async Task AnalyseAsync()
    {
        if (Busy) return;
        Busy = true; LastError = null; Raise();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        try
        {
            var skip = Breaker.Disabled();
            var exe = Environment.ProcessPath;
            var lang = Loc.Lang;
            var outcome = exe is null ? null : await Task.Run(() => AnalysisWorker.RunIsolated(exe, lang, TimeLimitSeconds, skip, ct));
            switch (outcome?.Result)
            {
                case IsolationResult.Ok:
                    Apply(outcome.Payload!.Snapshot, outcome.Payload.Inputs, skip, isolated: true);
                    Breaker.ReportSuccess(Inventory.StepNames.Concat(HealthCollector.StepNames).Except(skip));
                    break;
                case IsolationResult.TimedOut:
                    if (outcome.HungStep is not null) Breaker.ReportHang(outcome.HungStep);
                    LastError = Loc.T("home.timeout") + (outcome.HungStep is null ? "" : $" ({Loc.T("home.hungAt")}: {outcome.HungStep})");
                    break;
                case IsolationResult.Cancelled:
                    LastError = Loc.T("st.Cancelled");
                    break;
                default:
                    // The worker could not be started or failed: fall back to reading inside this process.
                    var (s, i) = await Task.Run(() => (Inventory.Collect(ct, null, skip), HealthCollector.Collect(null, skip)), ct);
                    Apply(s, i, skip, isolated: false);
                    break;
            }
        }
        catch (OperationCanceledException) { LastError = Loc.T("st.Cancelled"); }
        catch (Exception ex) { LastError = $"{Loc.T("home.failed")}: {ex.Message}"; }
        finally { Busy = false; Raise(); }
    }

    void Apply(Snapshot s, HealthInputs i, HashSet<string> skip, bool isolated)
    {
        Snapshot = s; Health = HealthEngine.Score(i); AnalysedAt = DateTime.Now; Skipped = skip.ToArray(); Isolated = isolated;
    }
}
