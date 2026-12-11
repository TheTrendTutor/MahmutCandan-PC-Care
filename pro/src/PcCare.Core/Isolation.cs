using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PcCare.Core;

/// <summary>Everything the analysis produces, in a form that can cross a process boundary.</summary>
public sealed class AnalysisPayload
{
    public Snapshot Snapshot { get; set; } = new();
    public HealthInputs Inputs { get; set; } = new();
    public List<string> Skipped { get; set; } = new();
}

public enum IsolationResult { Ok, TimedOut, Cancelled, WorkerFailed }

public sealed record AnalysisOutcome(IsolationResult Result, AnalysisPayload? Payload, string? HungStep, bool WorkerGone, double Seconds, string? Detail = null);

/// <summary>Remembers which sections hung. After two hangs in a row a section is left out for a while,
/// so one broken Windows provider cannot make every analysis wait for the time limit.</summary>
public sealed class ProviderBreaker
{
    public const int TripAfter = 2;
    public static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(10);
    readonly Dictionary<string, (int hangs, DateTime until)> _state = new();
    readonly Func<DateTime> _now;
    public ProviderBreaker(Func<DateTime>? now = null) { _now = now ?? (() => DateTime.UtcNow); }

    public void ReportHang(string step)
    {
        var (h, _) = _state.GetValueOrDefault(step);
        h++;
        _state[step] = (h, h >= TripAfter ? _now() + Cooldown : DateTime.MinValue);
    }
    /// <summary>A section that answered again starts with a clean record.</summary>
    public void ReportSuccess(IEnumerable<string> steps) { foreach (var s in steps) _state.Remove(s); }
    public HashSet<string> Disabled()
    {
        var now = _now();
        foreach (var k in _state.Where(kv => kv.Value.hangs >= TripAfter && kv.Value.until <= now).Select(kv => kv.Key).ToList()) _state.Remove(k);   // cooldown over: try again
        return _state.Where(kv => kv.Value.hangs >= TripAfter).Select(kv => kv.Key).ToHashSet();
    }
}

/// <summary>Runs the read-only analysis in a separate process. A Windows query that never returns cannot be stopped
/// from inside a process, but the whole process can be ended; that is the only way to really stop it.</summary>
public static class AnalysisWorker
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PreferredObjectCreationHandling = JsonObjectCreationHandling.Populate,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize(AnalysisPayload p) => JsonSerializer.Serialize(p, Json);
    public static AnalysisPayload? Deserialize(string json) => JsonSerializer.Deserialize<AnalysisPayload>(json, Json);

    /// <summary>Child side. Writes the result file only when everything finished.</summary>
    public static int RunChild(string outFile, ISet<string> skip, string? testHangStep)
    {
        try
        {
            void Step(string name)
            {
                try { Console.Out.WriteLine("step " + name); Console.Out.Flush(); } catch { }
                if (testHangStep == name) Thread.Sleep(Timeout.Infinite);   // test double for a provider that never answers
            }
            var payload = new AnalysisPayload { Skipped = skip.ToList() };
            payload.Snapshot = Inventory.Collect(default, Step, skip);
            payload.Inputs = HealthCollector.Collect(Step, skip);
            var tmp = outFile + ".part";
            File.WriteAllText(tmp, Serialize(payload));
            File.Move(tmp, outFile, true);
            return 0;
        }
        catch { return 1; }
    }

    /// <summary>Parent side. On timeout or cancel the worker process is ended and anything it might still have produced is discarded.</summary>
    public static AnalysisOutcome RunIsolated(string exePath, string lang, int timeoutSeconds, ISet<string> skip, CancellationToken ct, string? testHangStep = null)
    {
        var sw = Stopwatch.StartNew();
        var outFile = Path.Combine(Path.GetTempPath(), "mcpccare-" + Guid.NewGuid().ToString("N") + ".json");
        Process? p = null;
        try
        {
            var psi = new ProcessStartInfo(exePath) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            foreach (var a in new[] { "--worker", "analysis", outFile, "--lang", lang }) psi.ArgumentList.Add(a);
            if (skip.Count > 0) { psi.ArgumentList.Add("--skip"); psi.ArgumentList.Add(string.Join(",", skip)); }
            if (testHangStep is not null) { psi.ArgumentList.Add("--test-hang"); psi.ArgumentList.Add(testHangStep); }
            try { p = Process.Start(psi); } catch (Exception ex) { return new AnalysisOutcome(IsolationResult.WorkerFailed, null, null, true, sw.Elapsed.TotalSeconds, ex.Message); }
            if (p is null) return new AnalysisOutcome(IsolationResult.WorkerFailed, null, null, true, sw.Elapsed.TotalSeconds, "not started");
            string? last = null;
            p.OutputDataReceived += (_, e) => { if (e.Data is { } d && d.StartsWith("step ")) last = d[5..].Trim(); };
            p.BeginOutputReadLine();
            while (!p.WaitForExit(100))
            {
                bool cancel = ct.IsCancellationRequested, late = sw.Elapsed.TotalSeconds > timeoutSeconds;
                if (!cancel && !late) continue;
                bool gone = Kill(p);
                return new AnalysisOutcome(cancel ? IsolationResult.Cancelled : IsolationResult.TimedOut, null, last, gone, sw.Elapsed.TotalSeconds);
            }
            p.WaitForExit();
            if (p.ExitCode != 0 || !File.Exists(outFile)) return new AnalysisOutcome(IsolationResult.WorkerFailed, null, last, true, sw.Elapsed.TotalSeconds, "exit code " + p.ExitCode);
            var payload = Deserialize(File.ReadAllText(outFile));
            return payload is null
                ? new AnalysisOutcome(IsolationResult.WorkerFailed, null, last, true, sw.Elapsed.TotalSeconds, "empty result")
                : new AnalysisOutcome(IsolationResult.Ok, payload, null, true, sw.Elapsed.TotalSeconds);
        }
        catch (Exception ex) { if (p is not null) Kill(p); return new AnalysisOutcome(IsolationResult.WorkerFailed, null, null, p is null || p.HasExited, sw.Elapsed.TotalSeconds, ex.Message); }
        finally
        {
            try { p?.Dispose(); } catch { }
            foreach (var f in new[] { outFile, outFile + ".part" }) { try { if (File.Exists(f)) File.Delete(f); } catch { } }   // late or partial results are never used
        }
    }

    static bool Kill(Process p)
    {
        try { p.Kill(entireProcessTree: true); } catch { }
        try { return p.WaitForExit(10000); } catch { return false; }
    }
}
