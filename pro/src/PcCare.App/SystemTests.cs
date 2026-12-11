using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using PcCare.Core;

namespace PcCare.App;

/// <summary>Tests that need a real Windows machine: a real package update, the real elevated helper and a real hung worker.
/// They run on the disposable CI machine, never on a user's PC.</summary>
internal static class SystemTests
{
    sealed class Report
    {
        public readonly List<string> Lines = new(); public int Failed;
        public void Check(string name, bool ok, string detail = "") { if (!ok) Failed++; Lines.Add($"{(ok ? "OK  " : "FAIL")} {name}{(detail.Length > 0 ? " -> " + detail : "")}"); }
        public void Note(string text) => Lines.Add("     " + text);
        public void Save(string path) { Lines.Insert(0, $"result={(Failed == 0 ? "OK" : "FAILED")} failed={Failed} version={BuildInfo.InformationalVersion} tokenType={Elevation.Type()} (2 = elevated)"); File.WriteAllLines(path, Lines); }
    }

    /// <summary>Really updates one package through the engine and checks the result independently.</summary>
    public static async Task OperationAsync(App app, string dir, string package, bool viaBroker)
    {
        var r = new Report(); string mode = viaBroker ? "broker" : "direct";
        var file = Path.Combine(dir, $"OPTEST-{mode}.txt");
        try
        {
            Directory.CreateDirectory(dir);
            Theme.WingetConsent = true;   // disposable test machine: source and package agreements accepted for the test
            Services.HistoryPath = Path.Combine(dir, $"history-{mode}.jsonl");
            try { File.Delete(Services.HistoryPath); } catch { }
            Services.UseBrokerOverride = viaBroker; Services.Reset();
            var probe = new WingetPackageState(new ProcessWingetRunner(), true);

            var scan = await Task.Run(() => UpdateScanner.Scan(true));
            r.Note("scan: " + string.Join("; ", scan.Sources.Select(s => $"{s.Name}:{s.Status} {s.Message}")));
            int ix = scan.RowIds.FindIndex(id => id.Equals("winget|winget|" + package, StringComparison.OrdinalIgnoreCase));
            r.Check("package is offered for update by the scan", ix >= 0, package);
            if (ix < 0) { r.Save(file); app.Shutdown(3); return; }
            var row = scan.Rows[ix];
            var cand = new UpdateCandidate(row[0], scan.RowIds[ix].Split('|')[2], "winget", row[2], row[3]);
            var pkg = new PackageRef(cand.Id, cand.Source, cand.Available);
            var installedBefore = probe.InstalledVersion(pkg);
            r.Note($"candidate: {cand.Name} [{cand.Id}] {cand.Current} -> {cand.Available}; installed version read independently: {installedBefore}");

            var engine = Services.Engine;
            var states = new List<string>();
            engine.Changed += o => { lock (states) { if (states.Count == 0 || states[^1] != o.State.ToString()) states.Add(o.State.ToString()); } };
            var opt = new RunOptions { UseBroker = viaBroker, AcceptSourceAgreements = true, AcceptPackageAgreements = true };
            var (plan, refused) = engine.Plan(new[] { cand }, opt);
            r.Check("plan has exactly one operation, nothing refused", plan.Count == 1 && refused.Count == 0);
            // without consent nothing may run
            await Task.Run(() => engine.Run(plan, opt, default));
            r.Check("without consent the operation is not executed", probe.InstalledVersion(pkg) == installedBefore && plan[0].State == OpState.Cancelled, $"state={plan[0].State} key={plan[0].ErrorKey}");
            (plan, _) = engine.Plan(new[] { cand }, opt);
            foreach (var o in plan) { o.ConsentGiven = true; o.AgreementsAccepted = true; }
            var sw = Stopwatch.StartNew();
            await Task.Run(() => engine.Run(plan, opt, default));
            var op = plan[0];
            r.Note($"states: {string.Join(" > ", states)}  ({sw.Elapsed.TotalSeconds:0} s)");
            r.Note($"operation: state={op.State} via={op.Via} exit={(op.ExitCode is int c ? "0x" + c.ToString("X8") : "-")} verified={op.Verified} before={op.PreviousState} desired={op.DesiredState} actual={op.ActualState} key={op.ErrorKey} detail={op.ErrorDetail}");
            r.Check("operation ended as Succeeded", op.State == OpState.Succeeded);
            r.Check("result was verified by reading the version again", op.Verified == true && op.ActualState is not null && op.ActualState != installedBefore);
            r.Check($"ran through the expected path ({mode})", op.Via == mode, op.Via);
            var installedAfter = probe.InstalledVersion(pkg);
            r.Check("independent check: installed version is the new one", installedAfter is not null && installedAfter != installedBefore && installedAfter == op.ActualState, $"{installedBefore} -> {installedAfter}");

            var reread = new HistoryStore(Services.HistoryPath);
            var saved = reread.Load();
            var rec = saved.FirstOrDefault(o => o.Id == op.Id);
            r.Check("journal on disk has the finished operation", rec is not null && rec.State == OpState.Succeeded && rec.FinishedAt is not null && reread.DamagedLines == 0, $"records={saved.Count}");
            long size = new FileInfo(Services.HistoryPath).Length;
            await Task.Run(() => engine.Run(plan, opt, default));
            r.Check("a finished operation is not executed a second time", new FileInfo(Services.HistoryPath).Length == size && op.State == OpState.Succeeded);

            if (!viaBroker)
            {
                // a package that does not exist: the real tool must fail and the engine must say so
                var ghost = new UpdateCandidate("Ghost", "MahmutCandan.DoesNotExist.Test", "winget", "1.0", "2.0");
                var (p2, _) = engine.Plan(new[] { ghost }, opt);
                foreach (var o in p2) o.ConsentGiven = true;
                await Task.Run(() => engine.Run(p2, opt, default));
                r.Check("unknown package ends as Failed, never as success", p2[0].State == OpState.Failed && p2[0].Verified != true, $"key={p2[0].ErrorKey} exit=0x{p2[0].ExitCode ?? 0:X8}");
                // hostile package ids never reach the tool
                var hostile = new[] { "Git.Git & calc.exe", "--all", "Git.Git\" --override \"/x", "a|b", "..\\..\\x", "" };
                var (p3, ref3) = engine.Plan(hostile.Select(h => new UpdateCandidate("x", h, "winget", "1", "2")), opt);
                r.Check("hostile package ids are refused when planning", p3.Count == 0 && ref3.Count == hostile.Length, $"planned={p3.Count} refused={ref3.Count}");
                var (p4, ref4) = engine.Plan(new[] { new UpdateCandidate("x", "Git.Git", "https://evil.example", "1", "2"), new UpdateCandidate("x", "Git.Git", "winget", "1", "2 --location C:\\") }, opt);
                r.Check("unknown source and hostile version are refused", p4.Count == 0 && ref4.Count == 2);
                var (p5, ref5) = engine.Plan(new[] { cand, cand }, opt);
                r.Check("the same package twice in one request is planned once", p5.Count == 1 && ref5.Count == 1);
            }
            r.Save(file);
            app.Shutdown(r.Failed == 0 ? 0 : 3);
        }
        catch (Exception ex) { r.Check("no exception", false, ex.ToString()); try { r.Save(file); } catch { } app.Shutdown(1); }
    }

    /// <summary>The elevated helper under attack: wrong caller, wrong token, hostile and malformed requests.</summary>
    public static async Task BrokerAsync(App app, string dir)
    {
        var r = new Report(); var file = Path.Combine(dir, "BROKERTEST.txt");
        try
        {
            Directory.CreateDirectory(dir);
            string exe = Environment.ProcessPath!, ver = BuildInfo.InformationalVersion;
            await Task.Yield();

            // 1. the pipe is private to the current user
            using (var pipe = BrokerSession.CreatePipe("mcpccare-acl" + BrokerSession.NewToken()))
            {
                var rules = pipe.GetAccessControl().GetAccessRules(true, false, typeof(SecurityIdentifier)).Cast<PipeAccessRule>().ToList();
                var me = WindowsIdentity.GetCurrent().User!;
                r.Check("pipe access list holds exactly one entry: allow, current user", rules.Count == 1 && rules[0].AccessControlType == AccessControlType.Allow && rules[0].IdentityReference.Equals(me), string.Join(", ", rules.Select(x => $"{x.AccessControlType} {x.IdentityReference}")));
            }

            // 2. a real helper session
            using (var s = BrokerSession.Start(exe, ver, 60000))
            {
                r.Note($"helper started elevated via 'runas', pid {s.HelperProcessId}, version match {s.HelperVersion == ver}");
                long seq = 1000;
                BrokerMsg Req(string op, Dictionary<string, string>? args = null, string? id = null, long? forceSeq = null) =>
                    s.Exchange(new BrokerMsg { Kind = "request", Seq = forceSeq ?? ++seq, RequestId = id ?? Guid.NewGuid().ToString("N"), Op = op, Args = args ?? new() });
                Dictionary<string, string> Up(string id, string source = "winget", string? version = null)
                { var d = new Dictionary<string, string> { ["id"] = id, ["source"] = source }; if (version is not null) d["version"] = version; return d; }
                void Rejects(string name, BrokerMsg m, string why) => r.Check(name, !m.Accepted && m.Reject == why, $"accepted={m.Accepted} reject={m.Reject}");

                var ping = Req("ping");
                r.Check("ping is answered", ping.Accepted && ping.Text == "pong");
                Rejects("unknown operation type (\"shell.run\") is refused", Req("shell.run", new() { ["cmd"] = "calc.exe" }), "unknown-operation");
                Rejects("command injection in package id is refused", Req("winget.upgrade", Up("Git.Git & calc.exe")), "invalid-id");
                Rejects("option injection in package id is refused", Req("winget.upgrade", Up("Git.Git\" --override \"/x")), "invalid-id");
                Rejects("\"--all\" as package id is refused", Req("winget.upgrade", Up("--all")), "invalid-id");
                Rejects("path as package id is refused", Req("winget.upgrade", Up("C:\\Windows\\System32\\cmd.exe")), "invalid-id");
                Rejects("foreign package source is refused", Req("winget.upgrade", Up("Git.Git", "https://evil.example/src")), "invalid-source");
                Rejects("injection in version is refused", Req("winget.upgrade", Up("Git.Git", "winget", "1.0 --location C:\\")), "invalid-version");
                var extra = Up("Git.Git"); extra["override"] = "/quiet";
                Rejects("extra argument is refused", Req("winget.upgrade", extra), "unexpected-arguments");
                var flag = Up("Git.Git"); flag["acceptPackageAgreements"] = "yes please";
                Rejects("invalid flag value is refused", Req("winget.upgrade", flag), "invalid-flag");
                Rejects("missing arguments are refused", Req("winget.upgrade", new() { ["id"] = "Git.Git" }), "missing-arguments");
                Rejects("malformed request id is refused", Req("ping", null, "not-a-guid"), "invalid-request-id");
                var rid = Guid.NewGuid().ToString("N");
                r.Check("first use of a request id is accepted", Req("ping", null, rid).Accepted);
                Rejects("the same request sent again is refused (replay)", Req("ping", null, rid), "replayed-request");
                Rejects("an older sequence number is refused (replay)", Req("ping", null, null, 5), "replayed-sequence");
                Rejects("a message that is not a request is refused", s.Exchange(new BrokerMsg { Kind = "hello", Seq = ++seq, RequestId = Guid.NewGuid().ToString("N") }), "not-a-request");

                // a valid, typed request really runs the tool (a package that does not exist, so nothing is installed)
                var real = Req("winget.upgrade", Up("MahmutCandan.DoesNotExist.Test"));
                r.Check("a valid request is executed by the helper and the tool's real exit code comes back", real.Accepted && real.Started && real.ExitCode != 0, $"exit=0x{real.ExitCode:X8} text={real.Text.Replace('\n', ' ')}");

                // an oversized frame ends the session
                try { s.SendRawFrame(new byte[BrokerProtocol.MaxMessageBytes + 5000]); } catch (IOException) { }
                r.Check("oversized message: the helper stops serving and exits", s.HelperExited(15000));
            }

            // 3. a process other than the one that was started may not take the helper's place
            {
                string name = "mcpccare-" + BrokerSession.NewToken(), nonce = BrokerSession.NewToken();
                var pipe = BrokerSession.CreatePipe(name);
                using var p = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, Verb = "runas", Arguments = $"--broker {name} {nonce}", WindowStyle = ProcessWindowStyle.Hidden })!;
                string result = "accepted";
                try { BrokerSession.Accept(pipe, p, Environment.ProcessId, nonce, ver, 30000).Dispose(); } catch (BrokerUnavailableException ex) { result = ex.Message; }
                r.Check("connection from an unexpected process id is refused", result.StartsWith("unexpected process"), result);
                try { if (!p.WaitForExit(8000)) p.Kill(); } catch { }
            }
            // 4. the right process with the wrong one-time token
            {
                string name = "mcpccare-" + BrokerSession.NewToken();
                var pipe = BrokerSession.CreatePipe(name);
                using var p = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, Verb = "runas", Arguments = $"--broker {name} {BrokerSession.NewToken()}", WindowStyle = ProcessWindowStyle.Hidden })!;
                string result = "accepted";
                try { BrokerSession.Accept(pipe, p, p.Id, BrokerSession.NewToken(), ver, 30000).Dispose(); } catch (BrokerUnavailableException ex) { result = ex.Message; }
                r.Check("helper with the wrong one-time token is refused", result == "wrong token", result);
                try { if (!p.WaitForExit(8000)) p.Kill(); } catch { }
            }
            // 5. the helper refuses a pipe name it does not own the format of
            using (var p = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, Arguments = "--broker ..\\pipe\\evil x" })!)
            {
                bool exited = p.WaitForExit(20000);
                r.Check("helper started with a foreign pipe name exits at once", exited && p.ExitCode == 10, exited ? "exit " + p.ExitCode : "still running");
                if (!exited) { try { p.Kill(); } catch { } }
            }
            r.Check("user declining the Windows prompt (error 1223) is recognised as 'permission denied'", BrokerSession.IsElevationDenied(1223) && !BrokerSession.IsElevationDenied(5));
            r.Note("NOT tested here: a real declined consent prompt (the CI account is already elevated), a second Windows user trying to open the pipe, a signed helper.");
            r.Save(file);
            app.Shutdown(r.Failed == 0 ? 0 : 3);
        }
        catch (Exception ex) { r.Check("no exception", false, ex.ToString()); try { r.Save(file); } catch { } app.Shutdown(1); }
    }

    /// <summary>The isolated analysis worker with a section that never answers (test double).</summary>
    public static async Task IsolationAsync(App app, string dir)
    {
        var r = new Report(); var file = Path.Combine(dir, "ISOTEST.txt");
        try
        {
            Directory.CreateDirectory(dir);
            string exe = Environment.ProcessPath!;
            int Workers() => Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe)).Count(p => { try { return p.Id != Environment.ProcessId; } catch { return false; } finally { p.Dispose(); } });
            int baseline = Workers();
            var none = new HashSet<string>();

            var ok = await Task.Run(() => AnalysisWorker.RunIsolated(exe, "en", 120, none, default));
            r.Check("normal run: worker returns a full result", ok.Result == IsolationResult.Ok && ok.Payload is { } pl && pl.Snapshot.Sections.Count >= 6 && pl.Snapshot.Sections.All(s => s.Items.Count > 0),
                $"{ok.Result} sections={ok.Payload?.Snapshot.Sections.Count} seconds={ok.Seconds:0.0} detail={ok.Detail}");
            if (ok.Payload is not null)
            {
                var h = HealthEngine.Score(ok.Payload.Inputs);
                r.Check("health inputs survive the process boundary", h.Total > 5 && h.Measured > 0, $"measured {h.Measured}/{h.Total}");
            }

            // the user interface thread must stay free while a hung worker is being waited for
            var ticks = 0; var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            timer.Tick += (_, _) => ticks++; timer.Start();
            var hung = await Task.Run(() => AnalysisWorker.RunIsolated(exe, "en", 8, none, default, testHangStep: "gpu"));
            timer.Stop();
            r.Check("hung section: stopped at the time limit", hung.Result == IsolationResult.TimedOut && hung.Seconds < 25, $"{hung.Result} after {hung.Seconds:0.0} s");
            r.Check("hung section is identified", hung.HungStep == "gpu", hung.HungStep ?? "none");
            r.Check("the hung worker process was really ended", hung.WorkerGone && Workers() == baseline, $"workerGone={hung.WorkerGone} extraProcesses={Workers() - baseline}");
            r.Check("no result is taken from a worker that was stopped", hung.Payload is null);
            r.Check("user interface stayed responsive while waiting", ticks >= 40, $"{ticks} timer ticks in {hung.Seconds:0.0} s");

            var breaker = new ProviderBreaker();
            breaker.ReportHang("gpu");
            r.Check("one hang does not disable a section", breaker.Disabled().Count == 0);
            breaker.ReportHang("gpu");
            var skip = breaker.Disabled();
            r.Check("two hangs in a row disable the section temporarily", skip.SetEquals(new[] { "gpu" }));
            var skipped = await Task.Run(() => AnalysisWorker.RunIsolated(exe, "en", 120, skip, default, testHangStep: "gpu"));
            r.Check("with the section disabled the analysis completes without it", skipped.Result == IsolationResult.Ok && skipped.Payload is { } sp && sp.Snapshot.Sections.All(s => s.Key != "gpu") && sp.Snapshot.Sections.Count >= 5,
                $"{skipped.Result} sections={string.Join(",", skipped.Payload?.Snapshot.Sections.Select(s => s.Key) ?? Array.Empty<string>())}");

            using var cts = new CancellationTokenSource(1500);
            var cancelled = await Task.Run(() => AnalysisWorker.RunIsolated(exe, "en", 120, none, cts.Token, testHangStep: "cpu"));
            r.Check("cancel ends the worker", cancelled.Result == IsolationResult.Cancelled && cancelled.WorkerGone && cancelled.Seconds < 20 && Workers() == baseline, $"{cancelled.Result} after {cancelled.Seconds:0.0} s");
            r.Check("no result files are left in the temp folder", Directory.GetFiles(Path.GetTempPath(), "mcpccare-*.json*").Length == 0);
            r.Note("the hang is a test double inside the worker (a section that sleeps forever); a real broken Windows provider was not available.");
            r.Save(file);
            app.Shutdown(r.Failed == 0 ? 0 : 3);
        }
        catch (Exception ex) { r.Check("no exception", false, ex.ToString()); try { r.Save(file); } catch { } app.Shutdown(1); }
    }
}
