using System.Globalization;
using System.Management;

namespace PcCare.Core;

public enum WmiStatus { Ok, AccessDenied, NotFound, Timeout, Error }

/// <summary>Read-only WMI access. A failed query returns null (unknown), never an empty "all good" result.</summary>
public static class Wmi
{
    /// <summary>Per-query time limit so one hanging WMI provider cannot stall the whole analysis.</summary>
    public const int DefaultTimeoutSeconds = 15;

    public static List<Dictionary<string, object?>>? Query(string ns, string cls, string? where = null) => Query(ns, cls, where, out _);

    /// <summary>At most this many queries talk to WMI at the same time; the rest wait their turn (or give up as Timeout).</summary>
    public const int MaxConcurrentQueries = 3;
    static readonly SemaphoreSlim Slots = new(MaxConcurrentQueries, MaxConcurrentQueries);
    /// <summary>Test double: when set, answers queries instead of WMI (used to imitate slow, hanging or failing providers).</summary>
    public static Func<string, string, (List<Dictionary<string, object?>>? rows, WmiStatus status)>? TestProvider { get; set; }
    static int _running, _peak;
    /// <summary>Highest number of queries that ran at the same moment (for the concurrency test).</summary>
    public static int PeakConcurrency => _peak;
    public static void ResetPeak() => _peak = 0;

    public static List<Dictionary<string, object?>>? Query(string ns, string cls, string? where, out WmiStatus status, int timeoutSeconds = DefaultTimeoutSeconds)
    {
        if (!Slots.Wait(TimeSpan.FromSeconds(timeoutSeconds * 2))) { status = WmiStatus.Timeout; return null; }
        try
        {
            int now = Interlocked.Increment(ref _running);
            int seen; while (now > (seen = _peak) && Interlocked.CompareExchange(ref _peak, now, seen) != seen) { }
            return QueryCore(ns, cls, where, out status, timeoutSeconds);
        }
        finally { Interlocked.Decrement(ref _running); Slots.Release(); }
    }

    static List<Dictionary<string, object?>>? QueryCore(string ns, string cls, string? where, out WmiStatus status, int timeoutSeconds)
    {
        if (TestProvider is { } fake) { var (rows, st) = fake(ns, cls); status = st; return rows; }
        try
        {
            var list = new List<Dictionary<string, object?>>();
            var wql = "SELECT * FROM " + cls + (where is null ? "" : " WHERE " + where);
            var scope = new ManagementScope(ns, new ConnectionOptions { Timeout = TimeSpan.FromSeconds(timeoutSeconds) });
            var options = new System.Management.EnumerationOptions { Timeout = TimeSpan.FromSeconds(timeoutSeconds), ReturnImmediately = true, Rewindable = false };
            using var searcher = new ManagementObjectSearcher(scope, new ObjectQuery(wql), options);
            using var col = searcher.Get();
            foreach (ManagementBaseObject o in col)
            {
                var d = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                foreach (PropertyData p in o.Properties) d[p.Name] = p.Value;
                list.Add(d);
                o.Dispose();
            }
            status = WmiStatus.Ok;
            return list;
        }
        catch (ManagementException ex)
        {
            status = ex.ErrorCode switch
            {
                ManagementStatus.AccessDenied => WmiStatus.AccessDenied,
                ManagementStatus.InvalidNamespace or ManagementStatus.InvalidClass or ManagementStatus.NotFound or ManagementStatus.ProviderLoadFailure => WmiStatus.NotFound,
                ManagementStatus.Timedout => WmiStatus.Timeout,
                _ => WmiStatus.Error
            };
            return null;
        }
        catch (UnauthorizedAccessException) { status = WmiStatus.AccessDenied; return null; }
        catch { status = WmiStatus.Error; return null; }
    }

    public static InfoState ToInfoState(this WmiStatus s) => s switch
    {
        WmiStatus.AccessDenied => InfoState.AccessDenied,
        WmiStatus.NotFound => InfoState.NotSupported,
        _ => InfoState.Unknown
    };

    public static string? Str(this Dictionary<string, object?> r, string key)
    {
        if (!r.TryGetValue(key, out var v) || v is null) return null;
        var s = Convert.ToString(v, CultureInfo.InvariantCulture)?.Trim();
        return string.IsNullOrEmpty(s) ? null : s;
    }

    public static ulong? Num(this Dictionary<string, object?> r, string key)
    {
        if (!r.TryGetValue(key, out var v) || v is null) return null;
        try { return Convert.ToUInt64(v, CultureInfo.InvariantCulture); } catch { return null; }
    }

    public static bool? Flag(this Dictionary<string, object?> r, string key)
    {
        if (!r.TryGetValue(key, out var v) || v is null) return null;
        try { return Convert.ToBoolean(v, CultureInfo.InvariantCulture); } catch { return null; }
    }

    public static DateTime? Date(this Dictionary<string, object?> r, string key)
    {
        if (!r.TryGetValue(key, out var v) || v is null) return null;
        try
        {
            if (v is DateTime dt) return dt;
            var s = Convert.ToString(v, CultureInfo.InvariantCulture);
            return string.IsNullOrEmpty(s) ? null : ManagementDateTimeConverter.ToDateTime(s);
        }
        catch { return null; }
    }

    /// <summary>EDID strings come as ushort arrays padded with zeros.</summary>
    public static string? Chars(this Dictionary<string, object?> r, string key)
    {
        if (!r.TryGetValue(key, out var v) || v is not Array a) return null;
        var chars = new List<char>();
        foreach (var x in a) { var c = Convert.ToInt32(x, CultureInfo.InvariantCulture); if (c == 0) break; chars.Add((char)c); }
        var s = new string(chars.ToArray()).Trim();
        return s.Length == 0 ? null : s;
    }
}

public static class Fmt
{
    public static string? Bytes(ulong? b)
    {
        if (b is null) return null;
        double v = b.Value;
        string[] u = { "B", "KB", "MB", "GB", "TB" };
        int i = 0;
        while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
        return v.ToString(i >= 3 ? "0.#" : "0", CultureInfo.CurrentCulture) + " " + u[i];
    }

    public static string? Date(DateTime? d) => d?.ToString("yyyy-MM-dd");
    public static string? DateTimeText(DateTime? d) => d?.ToString("yyyy-MM-dd HH:mm");
}
