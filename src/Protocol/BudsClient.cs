// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (C) 2024 Jonathan Gobbo (Gadgetbridge)
// Copyright (C) 2026 iefedev
// Request/response flow and auth handshake ported from Gadgetbridge (RedmiBuds5ProProtocol, AGPL-3.0).

using System.Buffers.Binary;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace RedmiBudsSettings.Protocol;

public sealed class BudsException(string message, Exception? inner = null) : Exception(message, inner);

public sealed record Battery(int Level, bool Charging);

/// <summary>What the UI needs from a connection to the earbuds.</summary>
public interface IBudsLink : IDisposable
{
    bool IsOpen { get; }
    event Action<Battery?, Battery?, Battery?>? BatteryChanged;
    event Action<byte, byte[]>? ConfigChanged;
    event Action? Disconnected;
    Task<DeviceInfo> GetDeviceInfoAsync();
    /// <summary>Value bytes of one config item (after [len, 0x00, id]).</summary>
    Task<byte[]> GetConfigAsync(byte id);
    Task SetConfigAsync(byte id, byte[] value);
}

/// <summary>One authenticated link to the earbuds' control channel.</summary>
public sealed class BudsClient : IBudsLink
{
    static readonly Dictionary<byte, string> StatusText = new()
    {
        [1] = "failed", [2] = "unknown command", [3] = "busy", [7] = "invalid value", [9] = "not supported on this model",
    };

    const string LinkLost = "Connection to the earbuds was lost.";

    readonly Socket socket;
    readonly List<byte> buffer = [];
    readonly SemaphoreSlim sendLock = new(1, 1);
    readonly object pendingLock = new();
    readonly Dictionary<(byte op, byte seq), TaskCompletionSource<Frame>> pending = [];
    TaskCompletionSource<bool>? peerConfirmed;
    byte seq;
    readonly object wireLock = new();
    int closed;

    public event Action<Battery?, Battery?, Battery?>? BatteryChanged;
    public event Action<byte, byte[]>? ConfigChanged;
    public event Action? Disconnected;

    public bool IsOpen => Volatile.Read(ref closed) == 0;

    public RfcommRoute Route { get; }

    BudsClient(Socket s, RfcommRoute route)
    {
        socket = s;
        Route = route;
        new Thread(ReadLoop) { IsBackground = true, Name = "buds-reader" }.Start();
    }

    public static async Task<BudsClient> ConnectAsync(PairedDevice device, CancellationToken cancellationToken = default)
    {
        var failures = new List<Exception>();
        foreach (var route in Bluetooth.Routes(device))
        {
            cancellationToken.ThrowIfCancellationRequested();
            Socket? socket = null;
            BudsClient? client = null;
            try
            {
                socket = await Task.Run(() => Bluetooth.Connect(device, route, cancellationToken), cancellationToken)
                    .ConfigureAwait(false);
                if (route.RawAuthentication)
                {
                    using var stream = new NetworkStream(socket, ownsSocket: false);
                    await RawAuthentication.RunAsync(stream, RandomNumberGenerator.GetBytes(16), cancellationToken)
                        .ConfigureAwait(false);
                }

                client = new BudsClient(socket, route);
                using var cancel = cancellationToken.Register(client.Dispose);
                if (!route.RawAuthentication) await client.AuthenticateAsync().ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                return client;
            }
            catch (Exception error) when (error is BudsException or IOException or SocketException or OperationCanceledException)
            {
                if (client is not null) client.Dispose();
                else socket?.Dispose();
                cancellationToken.ThrowIfCancellationRequested();
                failures.Add(error);
            }
        }
        throw new BudsException("No authenticated control connection. Check that the earbuds are out of the case and connected to Windows.",
            new AggregateException(failures));
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref closed, 1) != 0) return;
        try { socket.Dispose(); } catch { }
        FailPending();
        Disconnected?.Invoke();
    }

    void FailPending()
    {
        lock (pendingLock)
        {
            foreach (var t in pending.Values) t.TrySetException(new BudsException(LinkLost));
            pending.Clear();
        }
        peerConfirmed?.TrySetException(new BudsException(LinkLost));
    }

    void ReadLoop()
    {
        var chunk = new byte[4096];
        try
        {
            while (IsOpen)
            {
                int n = socket.Receive(chunk);
                if (n <= 0) break;
                List<Frame> frames;
                lock (buffer)
                {
                    buffer.AddRange(chunk.AsSpan(0, n).ToArray());
                    frames = Frames.Split(buffer);
                }
                foreach (var f in frames) Dispatch(f);
            }
        }
        catch (SocketException) { }
        catch (ObjectDisposedException) { }
        catch (BudsException) { }
        Dispose();
    }

    void SendRaw(byte[] frame)
    {
        try
        {
            lock (wireLock)
            {
                var remaining = frame.AsSpan();
                while (!remaining.IsEmpty)
                {
                    int written = socket.Send(remaining);
                    if (written == 0) throw new SocketException((int)SocketError.ConnectionReset);
                    remaining = remaining[written..];
                }
            }
        }
        catch (Exception e) when (e is SocketException or ObjectDisposedException)
        {
            Dispose();
            throw new BudsException(LinkLost, e);
        }
    }

    void Dispatch(Frame f)
    {
        if (f.IsRequest)
        {
            switch (f.Op)
            {
                case Op.Auth when f.Payload.Length >= 17:
                    SendRaw(Frames.Encode(MsgType.Response, Op.Auth, f.Seq, [0x01, .. Auth.ChallengeResponse(f.Payload.AsSpan(1))]));
                    break;
                case Op.AuthConfirm:
                    SendRaw(Frames.Encode(MsgType.Response, Op.AuthConfirm, f.Seq, [0x01]));
                    peerConfirmed?.TrySetResult(true);
                    break;
                case Op.Report:
                    SendRaw(Frames.Encode(MsgType.Response, f.Op, f.Seq, []));
                    OnReport(f.Payload);
                    break;
                case Op.NotifyConfig:
                    SendRaw(Frames.Encode(MsgType.Response, f.Op, f.Seq, []));
                    OnNotifyConfig(f.Payload);
                    break;
            }
            return;
        }
        TaskCompletionSource<Frame>? t;
        lock (pendingLock)
        {
            if (pending.Remove((f.Op, f.Seq), out t)) { }
        }
        t?.TrySetResult(f);
    }

    void OnReport(byte[] payload)
    {
        foreach (var (id, data) in Frames.ParseTlv(payload))
            if (id == 0x00 && data.Length >= 1)
                BatteryChanged?.Invoke(BatteryAt(data, 0), BatteryAt(data, 1), BatteryAt(data, 2));
    }

    void OnNotifyConfig(byte[] payload)
    {
        foreach (var (id, value) in ParseConfigRecords(payload)) ConfigChanged?.Invoke(id, value);
    }

    /// <summary>Config notification payload: repeated [len, 0x00, id, values...].</summary>
    public static List<(byte Id, byte[] Value)> ParseConfigRecords(byte[] payload)
    {
        var list = new List<(byte, byte[])>();
        int i = 0;
        while (i + 2 < payload.Length)
        {
            int len = payload[i];
            if (len < 2 || i + 1 + len > payload.Length) break;
            list.Add((payload[i + 2], payload[(i + 3)..(i + 1 + len)]));
            i += len + 1;
        }
        return list;
    }

    public static Battery? ParseBattery(byte b) => (b & 0x7F) > 100 ? null : new Battery(b & 0x7F, (b & 0x80) != 0);

    internal static Battery? BatteryAt(ReadOnlySpan<byte> data, int index) =>
        index < data.Length ? ParseBattery(data[index]) : null;

    public async Task<byte[]> RequestAsync(byte op, byte[] payload, int timeoutMs = 3000)
    {
        if (!IsOpen) throw new BudsException("Not connected to the earbuds.");
        await sendLock.WaitAsync();
        Task<Frame> wait;
        try
        {
            byte s = seq++;
            var tcs = new TaskCompletionSource<Frame>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (pendingLock) pending[(op, s)] = tcs;
            SendRaw(Frames.Encode(MsgType.PhoneRequest, op, s, payload));
            wait = tcs.Task;
            if (await Task.WhenAny(wait, Task.Delay(timeoutMs)) != wait)
            {
                lock (pendingLock) pending.Remove((op, s));
                throw new BudsException("The earbuds did not respond.");
            }
        }
        finally
        {
            sendLock.Release();
        }
        var f = await wait;
        if (f.Status is byte st and not 0)
            throw new BudsException("The earbuds rejected the request: " + (StatusText.TryGetValue(st, out var t) ? t : $"status {st}"));
        return f.Payload;
    }

    async Task AuthenticateAsync()
    {
        peerConfirmed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var challenge = RandomNumberGenerator.GetBytes(16);
        var answer = await RequestAsync(Op.Auth, [0x01, .. challenge]);
        if (answer.Length != 17 || answer[0] != 1 ||
            !CryptographicOperations.FixedTimeEquals(answer.AsSpan(1), Auth.ChallengeResponse(challenge)))
            throw new BudsException("The earbuds returned an invalid authentication answer.");
        await RequestAsync(Op.AuthConfirm, [0x01, 0x00]);
        if (await Task.WhenAny(peerConfirmed.Task, Task.Delay(4000)) != peerConfirmed.Task)
            throw new BudsException("The earbuds did not complete authentication.");
        await peerConfirmed.Task;
    }

    public async Task<DeviceInfo> GetDeviceInfoAsync() =>
        DeviceInfo.Parse(Frames.ParseTlv(await RequestAsync(Op.DeviceInfo, [0xFF, 0xFF, 0xFF, 0xFF])));

    public async Task<byte[]> GetConfigAsync(byte id)
    {
        var p = await RequestAsync(Op.GetConfig, [0x00, id]);
        if (p.Length < 3 || p[0] != p.Length - 1 || p[1] != 0 || p[2] != id) throw new BudsException("Unexpected reply from the earbuds.");
        return p[3..];
    }

    public Task SetConfigAsync(byte id, byte[] value) =>
        RequestAsync(Op.SetConfig, [(byte)(value.Length + 2), 0x00, id, .. value], 2000);
}

public sealed record DeviceInfo(string Name, string? Firmware, Battery? Left, Battery? Right, Battery? Case, uint? ProductIdentity = null)
{
    public static DeviceInfo Parse(Dictionary<byte, byte[]> t)
    {
        static string Ver(byte[] b, int at) =>
            b.Length >= at + 2 ? $"{b[at] >> 4}.{b[at] & 0xF}.{b[at + 1] >> 4}.{b[at + 1] & 0xF}" : "?";
        var name = t.TryGetValue(0x00, out var n) ? System.Text.Encoding.UTF8.GetString(n) : "Earbuds";
        string? fw = t.TryGetValue(0x01, out var f) ? Ver(f, 0) : null;
        var bat = t.TryGetValue(0x07, out var b) ? b : [];
        uint? identity = t.TryGetValue(0x03, out var product) && product.Length == 4
            ? BinaryPrimitives.ReadUInt32BigEndian(product) : null;
        return new DeviceInfo(name.TrimEnd('\0'), fw,
            BudsClient.BatteryAt(bat, 0), BudsClient.BatteryAt(bat, 1), BudsClient.BatteryAt(bat, 2), identity);
    }
}


