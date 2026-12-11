using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace PcCare.App;

/// <summary>Cheap live readings through documented Win32 calls (no kernel driver, no admin rights).</summary>
internal static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    struct FILETIME { public uint Low; public uint High; public ulong Value => ((ulong)High << 32) | Low; }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

    [StructLayout(LayoutKind.Sequential)]
    struct MEMORYSTATUSEX
    {
        public uint dwLength; public uint dwMemoryLoad; public ulong ullTotalPhys; public ulong ullAvailPhys;
        public ulong ullTotalPageFile; public ulong ullAvailPageFile; public ulong ullTotalVirtual; public ulong ullAvailVirtual; public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX buffer);

    static ulong _idle, _total; static bool _cpuInit;

    /// <summary>CPU usage in percent since the previous call; null on the first call or on failure.</summary>
    public static double? CpuPercent()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user)) return null;
        ulong i = idle.Value, t = kernel.Value + user.Value;   // kernel time includes idle time
        double? res = null;
        if (_cpuInit && t > _total) res = Math.Clamp(100.0 * (1.0 - (double)(i - _idle) / (t - _total)), 0, 100);
        _idle = i; _total = t; _cpuInit = true;
        return res;
    }

    public static (double percent, ulong used, ulong total)? Memory()
    {
        var m = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (!GlobalMemoryStatusEx(ref m) || m.ullTotalPhys == 0) return null;
        var used = m.ullTotalPhys - m.ullAvailPhys;
        return (100.0 * used / m.ullTotalPhys, used, m.ullTotalPhys);
    }

    public enum NetState { Ok, Measuring, NoAdapter, Error }
    public readonly record struct NetSample(NetState State, double Down, double Up);

    static long _rx = -1, _tx = -1, _netTicks;
    static string _adapters = "";

    /// <summary>Bytes per second over the active physical interfaces. The baseline is thrown away (state Measuring)
    /// on the first call, when the adapter set changes (Wi-Fi/Ethernet switch, cable), when a counter goes backwards,
    /// and after a gap of more than five seconds (sleep/wake), so none of these can show up as a speed spike.</summary>
    public static NetSample NetworkRate()
    {
        try
        {
            long rx = 0, tx = 0; var ids = new List<string>();
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up) continue;
                if (n.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                // VPN and virtual adapters carry traffic that is already counted on the physical adapter.
                if (PcCare.Core.Modules.IsVirtualAdapter(n.Name, n.Description)) continue;
                var s = n.GetIPStatistics();
                rx += s.BytesReceived; tx += s.BytesSent; ids.Add(n.Id);
            }
            ids.Sort(StringComparer.Ordinal);
            var set = string.Join("|", ids);
            long now = System.Diagnostics.Stopwatch.GetTimestamp();   // monotonic: unaffected by clock changes
            double sec = _netTicks == 0 ? 0 : (now - _netTicks) / (double)System.Diagnostics.Stopwatch.Frequency;
            bool usable = _rx >= 0 && set == _adapters && rx >= _rx && tx >= _tx && sec > 0.2 && sec < 5;
            var result = ids.Count == 0 ? new NetSample(NetState.NoAdapter, 0, 0)
                       : usable ? new NetSample(NetState.Ok, (rx - _rx) / sec, (tx - _tx) / sec)
                       : new NetSample(NetState.Measuring, 0, 0);
            _rx = rx; _tx = tx; _netTicks = now; _adapters = set;
            return result;
        }
        catch { _rx = -1; return new NetSample(NetState.Error, 0, 0); }
    }
}
