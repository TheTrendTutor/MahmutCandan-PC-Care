using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PcCare.Core;

/// <summary>Every state an operation can be in. Terminal states are never changed again.</summary>
public enum OpState
{
    Planned, AwaitingConsent, AwaitingElevation, Queued, Downloading, Verifying, Installing, CheckingResult,
    Succeeded, PartiallySucceeded, Failed, Cancelled, RestartRequired, RollbackRequired, NotSupported, Unknown
}

public enum RiskLevel { Low, Medium, High }

/// <summary>One change to the system, from plan to verified result. This is also the history record.</summary>
public sealed class Operation
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string BatchId { get; set; } = "";
    /// <summary>Id of the failed operation this one retries (a finished operation is never run again itself).</summary>
    public string? RetryOf { get; set; }
    public string Type { get; set; } = "";
    public string Target { get; set; } = "";
    public string TargetName { get; set; } = "";
    public string Source { get; set; } = "";
    public string? PreviousState { get; set; }
    public string? DesiredState { get; set; }
    public string? ActualState { get; set; }
    public bool RequiresElevation { get; set; }
    public RiskLevel Risk { get; set; } = RiskLevel.Medium;
    public bool Reversible { get; set; }
    public string Plan { get; set; } = "";
    public bool ConsentGiven { get; set; }
    public bool AgreementsAccepted { get; set; }
    /// <summary>"none": nothing was backed up (program updates cannot be backed up by this tool).</summary>
    public string Backup { get; set; } = "none";
    /// <summary>"direct" (this process) or "broker" (elevated helper).</summary>
    public string Via { get; set; } = "direct";
    public OpState State { get; set; } = OpState.Planned;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public int? ExitCode { get; set; }
    /// <summary>Text key of the explanation shown to the user (never raw tool output).</summary>
    public string? ErrorKey { get; set; }
    public string? ErrorDetail { get; set; }
    /// <summary>True/false once the real result was checked; null when it could not be checked.</summary>
    public bool? Verified { get; set; }
    public bool RestartRequired { get; set; }

    [JsonIgnore] public bool IsTerminal => OperationRules.IsTerminal(State);
    [JsonIgnore] public TimeSpan? Duration => StartedAt is null || FinishedAt is null ? null : FinishedAt - StartedAt;
    public Operation Clone() => (Operation)MemberwiseClone();
}

public static class OperationRules
{
    public static bool IsTerminal(OpState s) => s is OpState.Succeeded or OpState.PartiallySucceeded or OpState.Failed or OpState.Cancelled
        or OpState.RestartRequired or OpState.RollbackRequired or OpState.NotSupported or OpState.Unknown;

    /// <summary>Decides the outcome of an update from what was really installed afterwards. Pure.</summary>
    public static (OpState state, bool? verified, string? errorKey) VerifyUpgrade(string? before, string? desired, string? after, OpState fromExitCode, string? exitKey)
    {
        static string N(string? v) => (v ?? "").Trim().TrimStart('<', ' ');
        bool known = !string.IsNullOrWhiteSpace(after);
        bool changed = known && N(after) != N(before);
        bool reached = known && !string.IsNullOrWhiteSpace(desired) && N(after) == N(desired);
        if (fromExitCode == OpState.Succeeded)
        {
            if (!known) return (OpState.Unknown, null, "op.unverified");                 // tool said OK, version unreadable
            if (reached || changed) return (OpState.Succeeded, true, null);
            return (OpState.Failed, false, "op.versionUnchanged");                       // "success" but nothing changed
        }
        if (fromExitCode == OpState.RestartRequired) return (OpState.RestartRequired, known ? reached || changed : null, exitKey);
        if (fromExitCode == OpState.Cancelled) return (OpState.Cancelled, known ? false : null, exitKey);
        // the tool reported a failure: believe it, unless the version really moved
        if (reached || changed) return (OpState.PartiallySucceeded, true, "op.errorButUpdated");
        return (fromExitCode, known ? false : null, exitKey);
    }
}

public sealed class HistoryWriteException : Exception { public HistoryWriteException(string m, Exception inner) : base(m, inner) { } }

/// <summary>Append-only operation journal: one JSON line per state change, each with a checksum.
/// A crash can at worst lose or truncate the last line; damaged lines are skipped and counted on load.</summary>
public sealed class HistoryStore
{
    public const int CompactAboveLines = 6000, KeepOperations = 1500;
    static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() }, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    readonly string _path; readonly object _gate = new();
    int _lines;
    public int DamagedLines { get; private set; }
    public string FilePath => _path;

    public HistoryStore(string path) { _path = path; }

    public static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MahmutCandan PC Care PRO", "history.jsonl");

    static string Sum(string json) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)), 0, 6);

    /// <summary>Records the current state of an operation. Throws HistoryWriteException when it cannot be written;
    /// callers must not start work they cannot record.</summary>
    public void Append(Operation op)
    {
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                var json = JsonSerializer.Serialize(op, Json);
                using var fs = new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.Read);
                var bytes = Encoding.UTF8.GetBytes(json + "\t" + Sum(json) + "\n");
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(true);   // on disk before the operation continues
                _lines++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
            { throw new HistoryWriteException(ex.Message, ex); }
        }
    }

    /// <summary>Latest known state of every operation, oldest first.</summary>
    public List<Operation> Load()
    {
        lock (_gate)
        {
            var latest = new Dictionary<string, Operation>(); var order = new List<string>();
            DamagedLines = 0; _lines = 0;
            if (!File.Exists(_path)) return new();
            foreach (var line in File.ReadLines(_path, Encoding.UTF8))
            {
                _lines++;
                int tab = line.LastIndexOf('\t');
                if (tab <= 0) { DamagedLines++; continue; }
                var json = line[..tab];
                if (Sum(json) != line[(tab + 1)..].Trim()) { DamagedLines++; continue; }
                try
                {
                    var op = JsonSerializer.Deserialize<Operation>(json, Json);
                    if (op is null || string.IsNullOrEmpty(op.Id)) { DamagedLines++; continue; }
                    if (!latest.ContainsKey(op.Id)) order.Add(op.Id);
                    latest[op.Id] = op;
                }
                catch (JsonException) { DamagedLines++; }
            }
            var list = order.Select(id => latest[id]).ToList();
            if (_lines > CompactAboveLines) Compact(list);
            return list;
        }
    }

    /// <summary>Keeps the newest operations only; written to a temporary file and swapped in.</summary>
    void Compact(List<Operation> all)
    {
        try
        {
            var keep = all.Skip(Math.Max(0, all.Count - KeepOperations)).ToList();
            var tmp = _path + ".tmp";
            File.WriteAllLines(tmp, keep.Select(o => { var j = JsonSerializer.Serialize(o, Json); return j + "\t" + Sum(j); }), new UTF8Encoding(false));
            File.Move(tmp, _path, overwrite: true);
            _lines = keep.Count;
            all.Clear(); all.AddRange(keep);
        }
        catch { /* compaction is housekeeping; the journal stays valid without it */ }
    }

    /// <summary>After a crash or forced close: operations that never reached a final state are marked "interrupted".
    /// They are not run again; the caller may re-check what is really installed.</summary>
    public List<Operation> RecoverInterrupted(Func<Operation, (OpState state, bool? verified, string? actual)>? recheck = null)
    {
        var fixedOps = new List<Operation>();
        foreach (var op in Load().Where(o => !o.IsTerminal))
        {
            bool started = op.StartedAt is not null;
            if (!started) { op.State = OpState.Cancelled; op.ErrorKey = "op.interruptedBeforeStart"; }
            else
            {
                op.State = OpState.Unknown; op.ErrorKey = "op.interrupted";
                if (recheck is not null)
                {
                    try { var (s, v, actual) = recheck(op); op.State = s; op.Verified = v; op.ActualState = actual; if (s == OpState.Succeeded) op.ErrorKey = "op.interruptedButDone"; }
                    catch { }
                }
            }
            op.FinishedAt = DateTime.UtcNow;
            try { Append(op); fixedOps.Add(op); } catch (HistoryWriteException) { }
        }
        return fixedOps;
    }
}
