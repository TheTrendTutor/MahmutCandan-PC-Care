using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;

namespace PcCare.Core;

/// <summary>One message between the user interface and the elevated helper. Fixed fields only.</summary>
public sealed class BrokerMsg
{
    public string Kind { get; set; } = "";          // hello | request | progress | result
    public long Seq { get; set; }
    public string RequestId { get; set; } = "";
    public string Op { get; set; } = "";
    public Dictionary<string, string> Args { get; set; } = new();
    public bool Accepted { get; set; }
    public string Reject { get; set; } = "";
    public int ExitCode { get; set; }
    public bool TimedOut { get; set; }
    public bool Started { get; set; }
    public string Text { get; set; } = "";
}

public sealed class BrokerProtocolException : Exception { public BrokerProtocolException(string m) : base(m) { } }

/// <summary>Length-prefixed JSON frames with a hard size limit.</summary>
public static class BrokerProtocol
{
    public const int Version = 1;
    public const int MaxMessageBytes = 64 * 1024;
    public const int MaxRequestsPerSession = 500;

    public static void Write(Stream s, BrokerMsg m)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(m);
        if (body.Length > MaxMessageBytes) throw new BrokerProtocolException("message too large");
        s.Write(BitConverter.GetBytes(body.Length), 0, 4);
        s.Write(body, 0, body.Length);
        s.Flush();
    }

    public static void WriteRaw(Stream s, byte[] body) { s.Write(BitConverter.GetBytes(body.Length), 0, 4); s.Write(body, 0, body.Length); s.Flush(); }

    /// <summary>Returns null when the other side closed the connection cleanly.</summary>
    public static BrokerMsg? Read(Stream s)
    {
        var head = new byte[4];
        int got = ReadFully(s, head, 4);
        if (got == 0) return null;
        if (got < 4) throw new BrokerProtocolException("truncated header");
        int len = BitConverter.ToInt32(head, 0);
        if (len <= 0 || len > MaxMessageBytes) throw new BrokerProtocolException("invalid length " + len);   // checked before anything is allocated or read
        var body = new byte[len];
        if (ReadFully(s, body, len) < len) throw new BrokerProtocolException("truncated body");
        try { return JsonSerializer.Deserialize<BrokerMsg>(body) ?? throw new BrokerProtocolException("empty message"); }
        catch (JsonException) { throw new BrokerProtocolException("not valid JSON"); }
    }

    static int ReadFully(Stream s, byte[] buf, int n)
    {
        int off = 0;
        while (off < n) { int r = s.Read(buf, off, n - off); if (r <= 0) break; off += r; }
        return off;
    }
}

/// <summary>What the elevated helper is willing to do. This is the whole privileged surface of the product:
/// a fixed list of typed operations, each with validated parameters. There is no "run this command".</summary>
public sealed class BrokerLogic
{
    readonly IWingetRunner _winget;
    readonly HashSet<string> _seen = new(StringComparer.Ordinal);
    long _lastSeq; int _count;
    public const int UpgradeTimeoutSeconds = 3600;

    public BrokerLogic(IWingetRunner winget) { _winget = winget; }

    static BrokerMsg Rejected(BrokerMsg r, string why) => new() { Kind = "result", Seq = r.Seq, RequestId = r.RequestId, Accepted = false, Reject = why };

    /// <summary>Validates a request and, only if everything is acceptable, performs it.</summary>
    public BrokerMsg Handle(BrokerMsg r, Action<string>? onLine = null)
    {
        if (r.Kind != "request") return Rejected(r, "not-a-request");
        if (++_count > BrokerProtocol.MaxRequestsPerSession) return Rejected(r, "session-limit");
        if (r.RequestId.Length != 32 || !r.RequestId.All(Uri.IsHexDigit)) return Rejected(r, "invalid-request-id");
        if (r.Seq <= _lastSeq) return Rejected(r, "replayed-sequence");
        if (!_seen.Add(r.RequestId)) return Rejected(r, "replayed-request");
        _lastSeq = r.Seq;
        switch (r.Op)
        {
            case "ping":
                if (r.Args.Count != 0) return Rejected(r, "unexpected-arguments");
                return new BrokerMsg { Kind = "result", Seq = r.Seq, RequestId = r.RequestId, Accepted = true, Started = true, Text = "pong" };
            case "winget.upgrade":
            {
                // exactly these keys, nothing else
                var allowed = new[] { "id", "source", "version", "acceptPackageAgreements", "acceptSourceAgreements" };
                if (r.Args.Keys.Any(k => Array.IndexOf(allowed, k) < 0)) return Rejected(r, "unexpected-arguments");
                if (!r.Args.TryGetValue("id", out var id) || !r.Args.TryGetValue("source", out var source)) return Rejected(r, "missing-arguments");
                r.Args.TryGetValue("version", out var version);
                foreach (var flag in new[] { "acceptPackageAgreements", "acceptSourceAgreements" })
                    if (r.Args.TryGetValue(flag, out var fv) && fv is not ("true" or "false")) return Rejected(r, "invalid-flag");
                var pkg = new PackageRef(id, source, string.IsNullOrEmpty(version) ? null : version);
                var bad = WingetCommand.Validate(pkg);
                if (bad is not null) return Rejected(r, bad);
                var args = WingetCommand.UpgradeArgs(pkg, r.Args.GetValueOrDefault("acceptPackageAgreements") == "true", r.Args.GetValueOrDefault("acceptSourceAgreements") == "true");
                if (args is null) return Rejected(r, "invalid-arguments");
                var run = _winget.Run(args, UpgradeTimeoutSeconds, onLine);
                var tail = string.Join("\n", (run.StdOut + "\n" + run.StdErr).Split('\n').Select(l => l.Trim()).Where(l => l.Length > 3).TakeLast(6));
                if (tail.Length > 1500) tail = tail[^1500..];
                return new BrokerMsg { Kind = "result", Seq = r.Seq, RequestId = r.RequestId, Accepted = true, Started = run.Started, TimedOut = run.TimedOut, ExitCode = run.ExitCode, Text = tail };
            }
            default:
                return Rejected(r, "unknown-operation");
        }
    }
}

public sealed class ElevationDeniedException : Exception { public ElevationDeniedException() : base("elevation denied") { } }
public sealed class BrokerUnavailableException : Exception { public BrokerUnavailableException(string m) : base(m) { } }

static class PipeNative
{
    [DllImport("kernel32.dll", SetLastError = true)] public static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint pid);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint pid);
}

/// <summary>User-interface side: starts the elevated helper for one batch and talks to it over a private pipe.
/// The pipe has a random name, accepts one connection, is restricted to the current user,
/// and the connecting process must be the very process that was started here.</summary>
public sealed class BrokerSession : IDisposable
{
    readonly NamedPipeServerStream _pipe; readonly Process? _proc; long _seq;
    public int HelperProcessId { get; }
    public string HelperVersion { get; private set; } = "";

    BrokerSession(NamedPipeServerStream pipe, Process? proc, int pid) { _pipe = pipe; _proc = proc; HelperProcessId = pid; }

    public static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24));

    public static NamedPipeServerStream CreatePipe(string name)
    {
        var sec = new PipeSecurity();
        sec.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User!, PipeAccessRights.FullControl, AccessControlType.Allow));
        // one instance only: nobody else can open a second server end under this name
        return NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 4096, 4096, sec);
    }

    /// <summary>Waits for the helper and checks who connected. Used directly by tests with their own "helper".</summary>
    public static BrokerSession Accept(NamedPipeServerStream pipe, Process? expected, int expectedPid, string nonce, string expectedVersion, int timeoutMs)
    {
        try
        {
            var wait = pipe.WaitForConnectionAsync();
            var sw = Stopwatch.StartNew();
            while (!wait.Wait(200))
            {
                if (expected is not null && expected.HasExited) throw new BrokerUnavailableException("helper exited before connecting (code " + expected.ExitCode + ")");
                if (sw.ElapsedMilliseconds > timeoutMs) throw new BrokerUnavailableException("helper did not connect in time");
            }
            if (!PipeNative.GetNamedPipeClientProcessId(pipe.SafePipeHandle, out var pid)) throw new BrokerUnavailableException("cannot identify the connecting process");
            if (pid != (uint)expectedPid) throw new BrokerUnavailableException("unexpected process connected (pid " + pid + ")");
            var hello = BrokerProtocol.Read(pipe);
            if (hello is null || hello.Kind != "hello") throw new BrokerUnavailableException("no hello");
            if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(hello.Text), Encoding.ASCII.GetBytes(nonce))) throw new BrokerUnavailableException("wrong token");
            if (hello.Op != expectedVersion) throw new BrokerUnavailableException("helper version differs");
            return new BrokerSession(pipe, expected, expectedPid) { HelperVersion = hello.Op };
        }
        catch { pipe.Dispose(); throw; }
    }

    /// <summary>Starts this same program elevated in helper mode. One Windows consent prompt per batch.</summary>
    public static BrokerSession Start(string exePath, string version, int timeoutMs = 120000)
    {
        var name = "mcpccare-" + NewToken();
        var nonce = NewToken();
        var pipe = CreatePipe(name);
        Process? p;
        try
        {
            p = Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true, Verb = "runas", Arguments = $"--broker {name} {nonce}", WindowStyle = ProcessWindowStyle.Hidden });
        }
        catch (System.ComponentModel.Win32Exception ex) { pipe.Dispose(); if (IsElevationDenied(ex.NativeErrorCode)) throw new ElevationDeniedException(); throw new BrokerUnavailableException(ex.Message); }
        if (p is null) { pipe.Dispose(); throw new BrokerUnavailableException("helper did not start"); }
        return Accept(pipe, p, p.Id, nonce, version, timeoutMs);
    }

    /// <summary>1223 = the user said No in the Windows consent prompt.</summary>
    public static bool IsElevationDenied(int nativeError) => nativeError == 1223;

    public BrokerMsg Send(string op, Dictionary<string, string> args, Action<string>? onLine = null) =>
        Exchange(new BrokerMsg { Kind = "request", Seq = Interlocked.Increment(ref _seq), RequestId = Guid.NewGuid().ToString("N"), Op = op, Args = args }, onLine);

    /// <summary>Sends a message as given (tests use this to send hostile requests) and waits for its result.</summary>
    public BrokerMsg Exchange(BrokerMsg request, Action<string>? onLine = null)
    {
        BrokerProtocol.Write(_pipe, request);
        while (true)
        {
            var m = BrokerProtocol.Read(_pipe) ?? throw new BrokerUnavailableException("helper closed the connection");
            if (m.Kind == "progress") { try { onLine?.Invoke(m.Text); } catch { } continue; }
            if (m.Kind == "result") return m;
            throw new BrokerProtocolException("unexpected message " + m.Kind);
        }
    }

    public void SendRawFrame(byte[] body) => BrokerProtocol.WriteRaw(_pipe, body);
    public BrokerMsg? ReadOne() => BrokerProtocol.Read(_pipe);
    public bool HelperExited(int waitMs) => _proc is null || _proc.WaitForExit(waitMs);

    public void Dispose()
    {
        try { _pipe.Dispose(); } catch { }
        // closing the pipe ends the helper; make sure it is really gone
        try { if (_proc is not null && !_proc.WaitForExit(5000)) _proc.Kill(); } catch { }
        try { _proc?.Dispose(); } catch { }
    }
}

/// <summary>Elevated side. Connects back to the pipe, proves it is the started process, then serves typed requests
/// until the pipe closes. It never listens for new clients and exits with its one session.</summary>
public static class BrokerWorker
{
    public static int Run(string pipeName, string nonce, string version, string ownPath, IWingetRunner? winget = null)
    {
        if (pipeName.Length > 80 || !pipeName.StartsWith("mcpccare-") || !pipeName.All(c => char.IsLetterOrDigit(c) || c == '-')) return 10;
        try
        {
            using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
            pipe.Connect(15000);
            // Only this same program may give orders: the pipe's server process must be another copy of this file.
            if (!PipeNative.GetNamedPipeServerProcessId(pipe.SafePipeHandle, out var serverPid)) return 11;
            string? serverPath = null;
            try { using var sp = Process.GetProcessById((int)serverPid); serverPath = sp.MainModule?.FileName; } catch { }
            if (serverPath is null || !string.Equals(Path.GetFullPath(serverPath), Path.GetFullPath(ownPath), StringComparison.OrdinalIgnoreCase)) return 12;
            BrokerProtocol.Write(pipe, new BrokerMsg { Kind = "hello", Text = nonce, Op = version });
            var logic = new BrokerLogic(winget ?? new ProcessWingetRunner());
            var gate = new object();
            while (true)
            {
                BrokerMsg? req;
                try { req = BrokerProtocol.Read(pipe); }
                catch (BrokerProtocolException) { return 13; }     // malformed or oversized input: stop serving
                if (req is null) return 0;
                var res = logic.Handle(req, line =>
                {
                    if (line.Length > 400) line = line[..400];
                    try { lock (gate) BrokerProtocol.Write(pipe, new BrokerMsg { Kind = "progress", RequestId = req.RequestId, Text = line }); } catch { }
                });
                lock (gate) BrokerProtocol.Write(pipe, res);
            }
        }
        catch (IOException) { return 0; }          // the user interface went away
        catch (TimeoutException) { return 14; }
        catch (Exception) { return 15; }
    }
}
