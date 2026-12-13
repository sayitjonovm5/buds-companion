using System.Runtime.InteropServices;

namespace RedmiBudsSettings.Protocol;

internal static class WindowsDiscovery
{
    private const int NoMoreItems = 259;

    [StructLayout(LayoutKind.Sequential)]
    private struct Search
    {
        public int Size;
        public int Authenticated;
        public int Remembered;
        public int Unknown;
        public int Connected;
        public int IssueInquiry;
        public byte InquiryTimeout;
        public nint Radio;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Device
    {
        public int Size;
        public ulong Address;
        public uint Class;
        public int Connected;
        public int Remembered;
        public int Authenticated;
        public SystemTime LastSeen;
        public SystemTime LastUsed;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)] public string Name;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemTime
    {
        public ushort Year, Month, DayOfWeek, Day, Hour, Minute, Second, Milliseconds;
    }

    [DllImport("bthprops.cpl", SetLastError = true)]
    private static extern nint BluetoothFindFirstDevice(ref Search search, ref Device info);
    [DllImport("bthprops.cpl", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool BluetoothFindNextDevice(nint query, ref Device info);
    [DllImport("bthprops.cpl")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool BluetoothFindDeviceClose(nint query);

    /// <summary>Null selects the registry fallback if Windows cannot enumerate this radio.</summary>
    public static List<PairedDevice>? Read()
    {
        var search = new Search { Size = Marshal.SizeOf<Search>(), Authenticated = 1, Remembered = 1 };
        var info = new Device { Size = Marshal.SizeOf<Device>() };
        nint query = BluetoothFindFirstDevice(ref search, ref info);
        if (query == 0) return Marshal.GetLastWin32Error() == NoMoreItems ? [] : null;
        var devices = new List<PairedDevice>();
        try
        {
            do
            {
                if ((info.Authenticated != 0 || info.Remembered != 0) && !string.IsNullOrWhiteSpace(info.Name))
                    devices.Add(new PairedDevice(info.Address.ToString("X12"), info.Name, info.Connected != 0));
            }
            while (BluetoothFindNextDevice(query, ref info));
            return devices.DistinctBy(device => device.Raw).ToList();
        }
        finally
        {
            BluetoothFindDeviceClose(query);
        }
    }
}

