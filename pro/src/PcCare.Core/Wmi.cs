using System.Globalization;
using System.Management;

namespace PcCare.Core;

/// <summary>Read-only WMI access. A failed query returns null (unknown), never an empty "all good" result.</summary>
public static class Wmi
{
    public static List<Dictionary<string, object?>>? Query(string ns, string cls, string? where = null)
    {
        try
        {
            var list = new List<Dictionary<string, object?>>();
            var wql = "SELECT * FROM " + cls + (where is null ? "" : " WHERE " + where);
            using var searcher = new ManagementObjectSearcher(ns, wql);
            using var col = searcher.Get();
            foreach (ManagementBaseObject o in col)
            {
                var d = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                foreach (PropertyData p in o.Properties) d[p.Name] = p.Value;
                list.Add(d);
                o.Dispose();
            }
            return list;
        }
        catch { return null; }
    }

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
