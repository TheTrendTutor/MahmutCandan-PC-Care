namespace PcCare.Core;

/// <summary>An update the user can choose: one row of the update centre.</summary>
public sealed record UpdateCandidate(string Name, string Id, string Source, string Current, string Available);

/// <summary>Performs one package update somewhere (this process, or the elevated helper).</summary>
public interface IUpgradeExecutor : IDisposable
{
    string Via { get; }
    ToolRun Upgrade(PackageRef package, bool acceptPackageAgreements, bool acceptSourceAgreements, Action<string>? onLine);
}

/// <summary>Reads what is really installed (used before and after every update).</summary>
public interface IPackageState { string? InstalledVersion(PackageRef package); }

public sealed class DirectExecutor : IUpgradeExecutor
{
    readonly IWingetRunner _runner;
    public DirectExecutor(IWingetRunner runner) { _runner = runner; }
    public string Via => "direct";
    public ToolRun Upgrade(PackageRef p, bool pkgAgree, bool srcAgree, Action<string>? onLine)
    {
        var args = WingetCommand.UpgradeArgs(p, pkgAgree, srcAgree);
        return args is null ? new ToolRun(false, false, -2, "", "invalid package reference") : _runner.Run(args, BrokerLogic.UpgradeTimeoutSeconds, onLine);
    }
    public void Dispose() { }
}

public sealed class BrokerExecutor : IUpgradeExecutor
{
    readonly BrokerSession _session;
    public BrokerExecutor(BrokerSession session) { _session = session; }
    public string Via => "broker";
    public ToolRun Upgrade(PackageRef p, bool pkgAgree, bool srcAgree, Action<string>? onLine)
    {
        var args = new Dictionary<string, string> { ["id"] = p.Id, ["source"] = p.Source, ["acceptPackageAgreements"] = pkgAgree ? "true" : "false", ["acceptSourceAgreements"] = srcAgree ? "true" : "false" };
        if (p.Version is not null) args["version"] = p.Version;
        var r = _session.Send("winget.upgrade", args, onLine);
        if (!r.Accepted) return new ToolRun(false, false, -2, "", "rejected by helper: " + r.Reject);
        return new ToolRun(r.Started, r.TimedOut, r.ExitCode, r.Text, "");
    }
    public void Dispose() => _session.Dispose();
}

public sealed class WingetPackageState : IPackageState
{
    readonly IWingetRunner _runner; readonly bool _acceptSource;
    public WingetPackageState(IWingetRunner runner, bool acceptSourceAgreements) { _runner = runner; _acceptSource = acceptSourceAgreements; }
    public string? InstalledVersion(PackageRef p)
    {
        var args = WingetCommand.ListArgs(p, _acceptSource);
        if (args is null) return null;
        var run = _runner.Run(args, 120, null);
        return run.Started && !run.TimedOut ? WingetCommand.InstalledVersionFromList(run.StdOut, p.Id) : null;
    }
}

public sealed class RunOptions
{
    public bool AcceptPackageAgreements { get; set; }
    public bool AcceptSourceAgreements { get; set; }
    /// <summary>Run through the elevated helper (one consent prompt for the whole batch).</summary>
    public bool UseBroker { get; set; }
}

/// <summary>The one place where system-changing work is planned, queued, executed, verified and recorded.</summary>
public sealed class OperationEngine
{
    readonly HistoryStore _history; readonly IPackageState _state;
    readonly Func<IUpgradeExecutor> _direct; readonly Func<IUpgradeExecutor>? _elevated;
    readonly object _gate = new();
    readonly HashSet<string> _activeTargets = new(StringComparer.OrdinalIgnoreCase);
    public event Action<Operation>? Changed;
    public bool Busy { get; private set; }

    public OperationEngine(HistoryStore history, IPackageState state, Func<IUpgradeExecutor> direct, Func<IUpgradeExecutor>? elevated)
    { _history = history; _state = state; _direct = direct; _elevated = elevated; }

    public HistoryStore History => _history;

    /// <summary>Turns the user's selection into operations. Nothing is executed here.
    /// Invalid references, duplicates and packages already queued or running are refused with a reason.</summary>
    public (List<Operation> plan, List<(UpdateCandidate candidate, string reason)> refused) Plan(IEnumerable<UpdateCandidate> selection, RunOptions opt, string? retryOfBatch = null)
    {
        var plan = new List<Operation>(); var refused = new List<(UpdateCandidate, string)>();
        var batch = Guid.NewGuid().ToString("N");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in selection)
        {
            var version = c.Available is "" or "Unknown" ? null : c.Available;
            var bad = WingetCommand.Validate(new PackageRef(c.Id, c.Source, version));
            if (bad is not null) { refused.Add((c, bad)); continue; }
            if (!seen.Add(c.Source + "|" + c.Id)) { refused.Add((c, "duplicate")); continue; }
            lock (_gate) if (_activeTargets.Contains(c.Source + "|" + c.Id)) { refused.Add((c, "already-running")); continue; }
            plan.Add(new Operation
            {
                BatchId = batch, Type = "winget.upgrade", Target = c.Id, TargetName = c.Name, Source = c.Source,
                PreviousState = c.Current, DesiredState = version, RequiresElevation = opt.UseBroker, Via = opt.UseBroker ? "broker" : "direct",
                Risk = RiskLevel.Medium, Reversible = false,   // a program update cannot be rolled back by this tool
                Plan = $"winget upgrade --id {c.Id} --exact --source {c.Source}" + (version is null ? "" : $" --version {version}") + " --silent",
                AgreementsAccepted = opt.AcceptPackageAgreements, State = OpState.Planned
            });
        }
        return (plan, refused);
    }

    void Set(Operation op, OpState state, bool record = true)
    {
        op.State = state;
        if (OperationRules.IsTerminal(state)) op.FinishedAt = DateTime.UtcNow;
        if (record) _history.Append(op);
        try { Changed?.Invoke(op); } catch { }
    }

    void Finish(Operation op, OpState state, string? key, string? detail = null)
    {
        op.ErrorKey = key; if (detail is not null) op.ErrorDetail = detail.Length > 300 ? detail[..300] : detail;
        try { Set(op, state); }
        catch (HistoryWriteException) { op.State = state; op.FinishedAt = DateTime.UtcNow; try { Changed?.Invoke(op); } catch { } }
    }

    /// <summary>Runs a confirmed plan, one package after the other. Never throws; every outcome ends up on the operation.
    /// Cancelling stops packages that have not started; a running installer is left to finish.</summary>
    public void Run(IReadOnlyList<Operation> plan, RunOptions opt, CancellationToken ct)
    {
        if (plan.Count == 0) return;
        Mutex? mutex = null; bool owned = false;
        var mine = new List<string>();
        try
        {
            // A finished or already started operation is never executed a second time.
            var known = _history.Load().ToDictionary(o => o.Id);
            var todo = plan.Where(o => o.State == OpState.Planned && o.ConsentGiven && !known.ContainsKey(o.Id)).ToList();
            foreach (var o in plan.Except(todo))
            {
                if (known.ContainsKey(o.Id)) continue;                       // leave recorded operations exactly as they are
                o.ErrorKey = o.ConsentGiven ? "op.notPlanned" : "op.noConsent"; o.State = OpState.Cancelled; o.FinishedAt = DateTime.UtcNow;
                try { Changed?.Invoke(o); } catch { }
            }
            if (todo.Count == 0) return;

            lock (_gate)
            {
                if (Busy) { foreach (var o in todo) { o.State = OpState.Failed; o.ErrorKey = "op.busy"; try { Changed?.Invoke(o); } catch { } } return; }
                Busy = true;
                foreach (var o in todo) { var k = o.Source + "|" + o.Target; _activeTargets.Add(k); mine.Add(k); }
            }
            // one instance of the program changes the system at a time
            try { mutex = new Mutex(false, @"Local\MahmutCandan.PCCarePro.Operations"); owned = mutex.WaitOne(0); } catch (AbandonedMutexException) { owned = true; } catch { owned = true; }
            if (!owned) { foreach (var o in todo) Finish(o, OpState.Failed, "op.busy"); return; }

            // If the journal cannot be written, nothing is started.
            try { foreach (var o in todo) Set(o, OpState.Queued); }
            catch (HistoryWriteException ex)
            {
                foreach (var o in todo) { o.State = OpState.Failed; o.ErrorKey = "op.historyWrite"; o.ErrorDetail = ex.Message; o.FinishedAt = DateTime.UtcNow; try { Changed?.Invoke(o); } catch { } }
                return;
            }

            IUpgradeExecutor? exec = null;
            try
            {
                if (opt.UseBroker)
                {
                    foreach (var o in todo) Set(o, OpState.AwaitingElevation);
                    try { exec = (_elevated ?? throw new BrokerUnavailableException("no helper configured"))(); }
                    catch (ElevationDeniedException) { foreach (var o in todo) Finish(o, OpState.Cancelled, "op.elevationDenied"); return; }
                    catch (Exception ex) { foreach (var o in todo) Finish(o, OpState.Failed, "op.brokerUnavailable", ex.Message); return; }
                    foreach (var o in todo) Set(o, OpState.Queued);
                }
                else exec = _direct();

                foreach (var op in todo)
                {
                    if (ct.IsCancellationRequested) { Finish(op, OpState.Cancelled, "op.cancelledBeforeStart"); continue; }
                    try { RunOne(op, exec, opt); }
                    catch (HistoryWriteException ex) { op.State = OpState.Unknown; op.ErrorKey = "op.historyWrite"; op.ErrorDetail = ex.Message; op.FinishedAt = DateTime.UtcNow; try { Changed?.Invoke(op); } catch { } }
                    catch (Exception ex) { Finish(op, OpState.Failed, "op.unexpected", ex.Message); }
                }
            }
            finally { try { exec?.Dispose(); } catch { } }
        }
        catch (HistoryWriteException) { /* already reported on the operations */ }
        finally
        {
            lock (_gate) { foreach (var k in mine) _activeTargets.Remove(k); if (mine.Count > 0) Busy = false; }
            if (owned) { try { mutex?.ReleaseMutex(); } catch { } }
            mutex?.Dispose();
        }
    }

    void RunOne(Operation op, IUpgradeExecutor exec, RunOptions opt)
    {
        var pkg = new PackageRef(op.Target, op.Source, op.DesiredState);
        op.StartedAt = DateTime.UtcNow; op.Via = exec.Via;
        var before = _state.InstalledVersion(pkg);
        if (before is not null) op.PreviousState = before;
        Set(op, OpState.Installing);
        void OnLine(string line)
        {
            var next = WingetProgress.Phase(line, op.State);
            if (next is not null && next != op.State) { op.State = next.Value; try { Changed?.Invoke(op); } catch { } }   // shown live, journaled at the next real step
        }
        var run = exec.Upgrade(pkg, opt.AcceptPackageAgreements, opt.AcceptSourceAgreements, OnLine);
        // Some installers refuse to run elevated: run that one package again without the helper.
        if (exec.Via == "broker" && run.Started && !run.TimedOut && run.ExitCode == WingetCommand.ProhibitsElevation)
        {
            using var direct = _direct();
            op.Via = "direct"; op.State = OpState.Installing;
            run = direct.Upgrade(pkg, opt.AcceptPackageAgreements, opt.AcceptSourceAgreements, OnLine);
        }
        op.ExitCode = run.Started && !run.TimedOut ? run.ExitCode : null;
        if (!run.Started)
        {
            Finish(op, run.ExitCode == -2 ? OpState.Failed : OpState.NotSupported, run.ExitCode == -2 ? "op.rejected" : "upd.noWinget", run.StdErr);
            return;
        }
        Set(op, OpState.CheckingResult);
        var after = _state.InstalledVersion(pkg);
        op.ActualState = after;
        if (run.TimedOut)
        {
            // We stopped waiting; the installer may still be running. Report what can be seen, never "failed" by guess.
            bool done = after is not null && after != before;
            op.Verified = after is null ? null : done;
            Finish(op, done ? OpState.Succeeded : OpState.Unknown, done ? null : "op.timeout");
            return;
        }
        var (fromExit, exitKey, restart) = WingetCommand.MapExit(run.ExitCode);
        var (state, verified, key) = OperationRules.VerifyUpgrade(before, op.DesiredState, after, fromExit, exitKey);
        op.Verified = verified; op.RestartRequired = restart;
        var detail = state is OpState.Succeeded ? null : run.StdOut.Split('\n').Select(l => l.Trim()).LastOrDefault(l => l.Length > 3 && l.Any(char.IsLetter));
        Finish(op, state, key, detail);
    }
}

/// <summary>Turns the history into the table shown on the history page.</summary>
public static class HistoryView
{
    public static readonly string[] Columns = { "c.time", "c.operation", "c.target", "c.before", "c.after", "c.result", "c.duration", "c.explanation" };

    public static string Explain(Operation o)
    {
        var text = o.ErrorKey is null ? "" : Loc.T(o.ErrorKey);
        if (o.ExitCode is int c && c != 0) text += $" (0x{c:X8})";
        if (o.State == OpState.Succeeded && o.Verified == true) text = Loc.T("op.verified");
        if (!o.Reversible && o.State is OpState.Succeeded or OpState.PartiallySucceeded) text += (text.Length > 0 ? " · " : "") + Loc.T("op.notReversible");
        if (o.RestartRequired) text += (text.Length > 0 ? " · " : "") + Loc.T("st.RestartRequired");
        return text.Trim();
    }

    public static TableResult Build(HistoryStore store)
    {
        var res = new TableResult();
        try
        {
            var ops = store.Load();
            foreach (var o in Enumerable.Reverse(ops))
            {
                var dur = o.Duration is TimeSpan d ? (d.TotalMinutes >= 1 ? $"{(int)d.TotalMinutes} {Loc.T("d.min")} {d.Seconds} s" : $"{d.TotalSeconds:0} s") : "";
                res.AddRow(o.Id, o.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), Loc.T("optype." + o.Type) + (o.Via == "broker" ? " · " + Loc.T("op.viaBroker") : ""),
                    o.TargetName.Length > 0 ? o.TargetName : o.Target, o.PreviousState ?? "", o.ActualState ?? (o.IsTerminal ? "" : o.DesiredState ?? ""), Loc.T("os." + o.State), dur, Explain(o));
            }
            int ok = ops.Count(o => o.State == OpState.Succeeded), bad = ops.Count(o => o.State == OpState.Failed), open = ops.Count(o => !o.IsTerminal);
            res.Sources.Add(new SourceStatus(Loc.T("src.history"), store.DamagedLines > 0 ? OpStatus.PartiallySucceeded : OpStatus.Succeeded,
                $"{ops.Count} {Loc.T("sw.records")} · {ok} {Loc.T("os.Succeeded")} · {bad} {Loc.T("os.Failed")} · {open} {Loc.T("hist.open")}" + (store.DamagedLines > 0 ? $" · {store.DamagedLines} {Loc.T("hist.damaged")}" : "")));
            res.Notes.Add(Loc.T("hist.note"));
        }
        catch (Exception ex) { res.Sources.Add(new SourceStatus(Loc.T("src.history"), OpStatus.Failed, ex.Message)); }
        res.Status = TableResult.Combine(res.Sources);
        return res;
    }
}
