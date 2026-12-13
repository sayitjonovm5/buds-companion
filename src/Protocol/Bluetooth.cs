using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Win32;

namespace RedmiBudsSettings.Protocol;

/// <summary>SOCKADDR_BTH for Winsock RFCOMM: family(2) | btAddr(8) | serviceClassId(16) | port(4).</summary>
sealed class BluetoothEndPoint(ulong address, Guid service, int port) : EndPoint
{
    public const AddressFamily Family = (AddressFamily)32; // AF_BTH
    public const ProtocolType Rfcomm = (ProtocolType)3;    // BTHPROTO_RFCOMM

    public override AddressFamily AddressFamily => Family;

    public override SocketAddress Serialize()
    {
        var sa = new SocketAddress(Family, 30);
        for (int i = 0; i < 8; i++) sa[2 + i] = (byte)(address >> (8 * i));
        var g = service.ToByteArray();
        for (int i = 0; i < 16; i++) sa[10 + i] = g[i];
        for (int i = 0; i < 4; i++) sa[26 + i] = (byte)(port >> (8 * i));
        return sa;
    }

    public override EndPoint Create(SocketAddress socketAddress) => this;
}

public sealed record PairedDevice(string Address, string Name, bool Connected = false)
{
    public ulong Raw => Convert.ToUInt64(Address.Replace(":", ""), 16);
    public override string ToString() => $"{Name}  ({Address})";

}

public sealed record RfcommRoute(string Name, Guid Service, int Channel, bool RawAuthentication);

public static class Bluetooth
{
    private static readonly RfcommRoute Miui = new("Xiaomi control", new("0000fd2d-0000-1000-8000-00805f9b34fb"), 0, false);
    private static readonly RfcommRoute PlayFallback = new("Xiaomi control (channel 6)", Guid.Empty, 6, false);
    private static readonly RfcommRoute XiaoAi = new("XiaoAI SPP", new("00001101-0000-1000-8000-008584d01810"), 0, true);
    private static readonly RfcommRoute Serial = new("Bluetooth SPP", new("00001101-0000-1000-8000-00805f9b34fb"), 0, true);

    public static IReadOnlyList<RfcommRoute> Routes(PairedDevice device)
    {
        var profile = EarbudProfiles.ByName(device.Name);
        if (profile?.WindowsOnly == true) return [];
        if (profile?.HardwareTested == true) return [Miui, PlayFallback, XiaoAi, Serial];
        if (profile?.Fd2dOnly == true) return [Miui];
        return [Miui, XiaoAi, Serial];
    }

    /// <summary>Returns connected pairs from the classic Bluetooth cache, or null if unavailable.</summary>
    public static List<PairedDevice>? ConnectedPairedDevices() =>
        WindowsDiscovery.Read()?.Where(device => device.Connected).ToList();

    /// <summary>Paired classic Bluetooth devices from Windows.</summary>
    public static List<PairedDevice> PairedDevices()
    {
        var live = WindowsDiscovery.Read();
        if (live is not null) return live;
        return CachedDevices();
    }

    private static List<PairedDevice> CachedDevices()
    {
        var list = new List<PairedDevice>();
        using var root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\BTHPORT\Parameters\Devices");
        if (root == null) return list;
        foreach (var mac in root.GetSubKeyNames())
        {
            using var k = root.OpenSubKey(mac);
            if (k?.GetValue("Name") is not byte[] raw || mac.Length != 12 || !ulong.TryParse(mac, System.Globalization.NumberStyles.HexNumber, null, out _)) continue;
            var name = Encoding.UTF8.GetString(raw).TrimEnd('\0');
            var addr = string.Join(":", Enumerable.Range(0, 6).Select(i => mac.Substring(i * 2, 2))).ToUpperInvariant();
            list.Add(new PairedDevice(addr, name));
        }
        return list;
    }

    internal static Socket Connect(PairedDevice device, RfcommRoute route, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var endpoint = new BluetoothEndPoint(device.Raw, route.Service, route.Channel);
        var socket = new Socket(BluetoothEndPoint.Family, SocketType.Stream, BluetoothEndPoint.Rfcomm)
        {
            SendTimeout = 3000
        };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var cancelConnect = timeout.Token.Register(socket.Dispose);
        timeout.CancelAfter(TimeSpan.FromSeconds(6));
        try
        {
            socket.Connect(endpoint);
            timeout.CancelAfter(Timeout.Infinite);
            timeout.Token.ThrowIfCancellationRequested();
            return socket;
        }
        catch (Exception error) when (error is SocketException or ObjectDisposedException or OperationCanceledException)
        {
            socket.Dispose();
            cancellationToken.ThrowIfCancellationRequested();
            throw new BudsException($"Could not open {route.Name}.", error);
        }
    }
}


