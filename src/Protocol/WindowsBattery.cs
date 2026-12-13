using System.Runtime.InteropServices;

namespace RedmiBudsSettings.Protocol;

public static class WindowsBattery
{
    // The Windows HFP battery property is a single headset-wide percentage.
    private static readonly PropertyKey BatteryKey = new(new("104ea319-6ee2-4701-bd47-8ddbf425bbe5"), 2);
    private static readonly PropertyKey ContainerKey = new(new("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c"), 2);
    private const uint EnumeratorFilter = 1, Present = 0x100;
    private const uint ByteType = 3, GuidType = 13;

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct PropertyKey(Guid format, uint id)
    {
        public readonly Guid Format = format;
        public readonly uint Id = id;
    }

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint CM_Locate_DevNodeW(out uint node, string instanceId, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint CM_Get_DevNode_PropertyW(uint node, in PropertyKey key, out uint type,
        [Out] byte[] data, ref uint size, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint CM_Get_Device_ID_List_SizeW(out uint capacity, string filter, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint CM_Get_Device_ID_ListW(string filter, [Out] char[] data, uint capacity, uint flags);

    public static int? Read(PairedDevice device)
    {
        if (!device.Connected) return null;
        var classic = DeviceIds("BTHENUM");
        var instance = classic.FirstOrDefault(id =>
            id.StartsWith($@"BTHENUM\DEV_{device.Raw:X12}\", StringComparison.OrdinalIgnoreCase));
        if (instance is null || CM_Locate_DevNodeW(out uint root, instance, 0) != 0) return null;

        if (ReadLevel(root) is int level) return level;
        var rootContainer = ReadProperty(root, ContainerKey, GuidType, 16);
        if (rootContainer is null || new Guid(rootContainer) == Guid.Empty) return null;
        foreach (var id in classic.Concat(DeviceIds("BTHHFENUM")))
        {
            if (CM_Locate_DevNodeW(out uint node, id, 0) != 0) continue;
            var container = ReadProperty(node, ContainerKey, GuidType, 16);
            if (container is not null && container.AsSpan().SequenceEqual(rootContainer) && ReadLevel(node) is int value)
                return value;
        }

        return null;
    }

    private static string[] DeviceIds(string enumerator)
    {
        const uint flags = EnumeratorFilter | Present;
        if (CM_Get_Device_ID_List_SizeW(out uint capacity, enumerator, flags) != 0 || capacity is < 2 or > 1_000_000)
            return [];
        var buffer = new char[capacity];
        return CM_Get_Device_ID_ListW(enumerator, buffer, capacity, flags) == 0
            ? new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries) : [];
    }

    private static int? ReadLevel(uint node) => ReadProperty(node, BatteryKey, ByteType, 1) is [<= 100] and var bytes
        ? bytes[0] : null;

    private static byte[]? ReadProperty(uint node, PropertyKey key, uint expectedType, uint expectedSize)
    {
        uint size = expectedSize;
        var data = new byte[size];
        return CM_Get_DevNode_PropertyW(node, in key, out uint type, data, ref size, 0) == 0 &&
            type == expectedType && size == expectedSize ? data : null;
    }
}


