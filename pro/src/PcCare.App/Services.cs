using System.Runtime.InteropServices;
using System.Security.Principal;
using PcCare.Core;

namespace PcCare.App;

/// <summary>The operation engine and its parts. Tests replace the parts that would really change the machine.</summary>
internal static class Services
{
    public static string HistoryPath { get; set; } = HistoryStore.DefaultPath;
    public static Func<IUpgradeExecutor>? DirectOverride { get; set; }
    public static Func<IUpgradeExecutor>? ElevatedOverride { get; set; }
    public static IPackageState? StateOverride { get; set; }
    /// <summary>Null = decide from the Windows token; tests force one path.</summary>
    public static bool? UseBrokerOverride { get; set; }
    public static bool RescanAfterRun { get; set; } = true;

    static OperationEngine? _engine; static HistoryStore? _history;
    public static HistoryStore History => _history ??= new HistoryStore(HistoryPath);
    public static OperationEngine Engine => _engine ??= Create();
    public static void Reset() { _engine = null; _history = null; }

    static OperationEngine Create()
    {
        var runner = new ProcessWingetRunner();
        var state = StateOverride ?? new WingetPackageState(runner, Theme.WingetConsent == true);
        Func<IUpgradeExecutor> direct = DirectOverride ?? (() => new DirectExecutor(runner));
        Func<IUpgradeExecutor> elevated = ElevatedOverride ?? (() => new BrokerExecutor(BrokerSession.Start(Environment.ProcessPath!, BuildInfo.InformationalVersion)));
        return new OperationEngine(History, state, direct, elevated);
    }

    /// <summary>After an unclean exit: mark unfinished operations and look at what is really installed. Nothing is re-run.</summary>
    public static int RecoverInterrupted()
    {
        try
        {
            var state = StateOverride ?? new WingetPackageState(new ProcessWingetRunner(), Theme.WingetConsent == true);
            return History.RecoverInterrupted(op =>
            {
                if (op.Type != "winget.upgrade") return (OpState.Unknown, null, null);
                var now = state.InstalledVersion(new PackageRef(op.Target, op.Source, op.DesiredState));
                var (s, v, _) = OperationRules.VerifyUpgrade(op.PreviousState, op.DesiredState, now, OpState.Succeeded, null);
                return (s == OpState.Succeeded ? OpState.Succeeded : OpState.Unknown, v, now);
            }).Count;
        }
        catch { return 0; }
    }

    public static bool UseBroker => UseBrokerOverride ?? Elevation.IsLimitedAdmin;
}

/// <summary>What kind of token this process has.</summary>
internal static class Elevation
{
    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool GetTokenInformation(IntPtr token, int infoClass, out int info, int length, out int returned);
    const int TokenElevationType = 18;

    /// <summary>1 = default (standard user, or administrator with UAC off), 2 = full (elevated), 3 = limited (administrator, not elevated). 0 = unknown.</summary>
    public static int Type()
    {
        try { using var id = WindowsIdentity.GetCurrent(); return GetTokenInformation(id.Token, TokenElevationType, out int t, sizeof(int), out _) ? t : 0; }
        catch { return 0; }
    }

    /// <summary>An administrator running without elevation: one consent prompt can lift the whole batch.
    /// A standard user is not sent through the helper: it would run as a different account and install into the wrong profile.</summary>
    public static bool IsLimitedAdmin => Type() == 3;
    public static bool IsElevated => Type() == 2;
}
