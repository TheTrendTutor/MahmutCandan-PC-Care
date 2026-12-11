using System.Runtime.InteropServices;

namespace PcCare.Core;

/// <summary>A graphics adapter as DirectX reports it. This is the authoritative source for video memory:
/// it is 64-bit and separates dedicated memory from memory shared with the system.</summary>
public sealed record DxgiAdapter(string Description, uint VendorId, uint DeviceId, ulong DedicatedVideoMemory, ulong DedicatedSystemMemory, ulong SharedSystemMemory, bool IsSoftware);

/// <summary>Minimal DXGI access through the COM vtable (no extra package, no driver, no admin rights).</summary>
public static class Dxgi
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DXGI_ADAPTER_DESC1
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public uint VendorId, DeviceId, SubSysId, Revision;
        public UIntPtr DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
        public uint LuidLow; public int LuidHigh;
        public uint Flags;
    }

    [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid riid, out IntPtr factory);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int EnumAdapters1Fn(IntPtr self, uint index, out IntPtr adapter);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int GetDesc1Fn(IntPtr self, out DXGI_ADAPTER_DESC1 desc);

    // vtable slots: IUnknown 0-2, IDXGIObject 3-6, IDXGIFactory 7-11, IDXGIFactory1.EnumAdapters1 = 12
    //               IDXGIAdapter 7-9, IDXGIAdapter1.GetDesc1 = 10
    const int SlotEnumAdapters1 = 12, SlotGetDesc1 = 10;
    const int DXGI_ERROR_NOT_FOUND = unchecked((int)0x887A0002);

    static T Method<T>(IntPtr comObject, int slot) where T : Delegate
    {
        var vtable = Marshal.ReadIntPtr(comObject);
        return Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(vtable, slot * IntPtr.Size));
    }

    /// <summary>Returns null when DXGI is unavailable (the caller then falls back to less reliable sources).</summary>
    public static List<DxgiAdapter>? Adapters()
    {
        IntPtr factory = IntPtr.Zero;
        try
        {
            var iid = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");   // IDXGIFactory1
            if (CreateDXGIFactory1(ref iid, out factory) < 0 || factory == IntPtr.Zero) return null;
            var enumAdapters = Method<EnumAdapters1Fn>(factory, SlotEnumAdapters1);
            var list = new List<DxgiAdapter>();
            for (uint i = 0; i < 16; i++)
            {
                int hr = enumAdapters(factory, i, out var adapter);
                if (hr == DXGI_ERROR_NOT_FOUND || hr < 0 || adapter == IntPtr.Zero) break;
                try
                {
                    if (Method<GetDesc1Fn>(adapter, SlotGetDesc1)(adapter, out var d) >= 0)
                        list.Add(new DxgiAdapter(d.Description ?? "", d.VendorId, d.DeviceId, d.DedicatedVideoMemory.ToUInt64(), d.DedicatedSystemMemory.ToUInt64(), d.SharedSystemMemory.ToUInt64(), (d.Flags & 2) != 0));
                }
                finally { Marshal.Release(adapter); }
            }
            return list;
        }
        catch { return null; }
        finally { if (factory != IntPtr.Zero) Marshal.Release(factory); }
    }

    /// <summary>Finds the DXGI adapter for a PnP device id such as PCI\VEN_10DE&amp;DEV_25A2&amp;...</summary>
    public static DxgiAdapter? Match(IEnumerable<DxgiAdapter> adapters, string? pnpDeviceId, string? name)
    {
        if (pnpDeviceId is not null)
        {
            var m = System.Text.RegularExpressions.Regex.Match(pnpDeviceId, @"VEN_([0-9A-Fa-f]{4})&DEV_([0-9A-Fa-f]{4})");
            if (m.Success)
            {
                uint ven = Convert.ToUInt32(m.Groups[1].Value, 16), dev = Convert.ToUInt32(m.Groups[2].Value, 16);
                var hit = adapters.FirstOrDefault(a => !a.IsSoftware && a.VendorId == ven && a.DeviceId == dev);
                if (hit is not null) return hit;
            }
        }
        return name is null ? null : adapters.FirstOrDefault(a => !a.IsSoftware && string.Equals(a.Description.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
