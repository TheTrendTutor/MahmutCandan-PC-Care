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

    static long _rx = -1, _tx = -1; static DateTime _netAt;

    /// <summary>Bytes per second (down, up) over the active physical interfaces; null on the first call,
    /// after a counter reset and when the adapter set changes (sleep/wake, cable, Wi-Fi switch).</summary>
    public static (double down, double up)? NetworkRate()
    {
        try
        {
            long rx = 0, tx = 0;
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up) continue;
                if (n.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                // VPN and virtual adapters carry traffic that is already counted on the physical adapter.
                if (PcCare.Core.Modules.IsVirtualAdapter(n.Name, n.Description)) continue;
                var s = n.GetIPStatistics();
                rx += s.BytesReceived; tx += s.BytesSent;
            }
            var now = DateTime.UtcNow;
            (double, double)? res = null;
            if (_rx >= 0)
            {
                var sec = (now - _netAt).TotalSeconds;
                if (sec > 0.2 && rx >= _rx && tx >= _tx) res = ((rx - _rx) / sec, (tx - _tx) / sec);
            }
            _rx = rx; _tx = tx; _netAt = now;
            return res;
        }
        catch { return null; }
    }
}
