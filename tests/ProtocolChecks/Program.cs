using BudsCompanion;
using RedmiBudsSettings.Protocol;

Check("request encoding", () =>
    Require(Convert.ToHexString(Frames.Encode(0xC4, 2, 7, [0xFF, 0xFF, 0xFF, 0xFF])) ==
        "FEDCBAC402000507FFFFFFFFEF"));
Check("reply sequence and payload", () =>
{
    var response = Frames.Split([.. Frames.Encode(4, 0xF3, 0x9D, [3, 0, 7, 5])]).Single();
    Require(!response.IsRequest && response.Status == 0 && response.Seq == 0x9D);
    Require(response.Payload.SequenceEqual(new byte[] { 3, 0, 7, 5 }));
});
Check("fragmentation at every byte boundary", () =>
{
    var bytes = Frames.Encode(0xC4, 2, 7, [0xFF, 0xFF]);
    for (int split = 1; split < bytes.Length; split++)
    {
        List<byte> buffer = [0, .. bytes[..split]];
        Require(Frames.Split(buffer).Count == 0);
        buffer.AddRange(bytes[split..]);
        var frame = Frames.Split(buffer).Single();
        Require(frame.Seq == 7 && buffer.Count == 0);
    }
});
Check("corrupt frame followed by valid frames", () =>
{
    var malformed = Frames.Encode(4, 2, 1, []);
    malformed[^1] = 0;
    var valid = Frames.Encode(4, 2, 2, []);
    var frames = Frames.Split([.. malformed, .. valid, .. valid]);
    Require(frames.Count == 2 && frames.All(frame => frame.Seq == 2));
});
Check("battery level and charging bit", () =>
{
    Require(BudsClient.ParseBattery(100) == new Battery(100, false));
    Require(BudsClient.ParseBattery(0x80 | 37) == new Battery(37, true));
    Require(BudsClient.ParseBattery(0xFF) is null && BudsClient.ParseBattery(101) is null);
});
Check("device information with missing case reading", () =>
{
    var fields = Frames.ParseTlv([3, 1, 0x20, 0x22, 4, 7, 94, 93, 0xFF]);
    var info = DeviceInfo.Parse(fields);
    Require(info.Firmware == "2.0.2.2" && info.Left?.Level == 94 && info.Right?.Level == 93 && info.Case is null);
});
Check("authentication reference vectors", () =>
{
    var vectors = new[]
    {
        ("00000000000000000000000000000000", "BCA5905BC849392E7BF9FDCDC570EF77"),
        ("FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF", "F26249F9A7BC42731FEB945FD9E8D06F"),
        ("000102030405060708090A0B0C0D0E0F", "8713913C41434E091CAD794A1B5D95C4")
    };
    foreach (var (challenge, expected) in vectors)
        Require(Convert.ToHexString(Auth.ChallengeResponse(Convert.FromHexString(challenge))) == expected);
});
Check("profile coverage and unique hardware identity", () =>
{
    Require(EarbudProfiles.All.Count == 30);
    var ids = EarbudProfiles.All.Where(profile => profile.ProductIdentity != 0).Select(profile => profile.ProductIdentity).ToArray();
    Require(ids.Length == ids.Distinct().Count());
    Require(EarbudProfiles.All.All(profile => profile.Gestures.Select(gesture => gesture.Type).Distinct().Count() == profile.Gestures.Count));
    Require(EarbudProfiles.All.Count(profile => profile.HardwareTested) == 1);
});
Check("identity disambiguates variations and regional names", () =>
{
    Require(EarbudProfiles.ByName("REDMI\u00A0Buds 8 Lite")?.ModelNumber == "M2539E1");
    Require(EarbudProfiles.ByName("Xiaomi Buds 5 Pro WiFi")?.ModelNumber == "M2438E1");
    Require(EarbudProfiles.Resolve("Redmi Buds 8", "", 0x271750EF)?.Name == "Redmi Buds 8 Lite");
    Require(EarbudProfiles.Resolve("Redmi Buds 6 Play", "", 0x27171111) is null);
    Require(EarbudProfiles.IsCandidate("Xiaomi Buds 9") && !EarbudProfiles.IsCandidate("Xiaomi Smart Band"));
});
Check("route authentication and model-specific fallbacks", () =>
{
    var play = Bluetooth.Routes(new PairedDevice("0A0000000001", "Redmi Buds 6 Play"));
    Require(play.Count == 4 && play[1].Channel == 6 && !play[0].RawAuthentication);
    Require(play.Skip(2).All(route => route.RawAuthentication && route.Channel == 0));
    Require(Bluetooth.Routes(new PairedDevice("0A0000000001", "Xiaomi Buds 6")).All(route => route.Channel == 0));
    Require(Bluetooth.Routes(new PairedDevice("0A0000000001", "Redmi Buds 4 Lite")).Count == 0);
});
Check("firmware-specific presets and unsupported actions stay separate", () =>
{
    var bud5 = EarbudProfiles.ByName("Xiaomi Buds 5")!;
    Require(bud5.PresetsFor("3.0.7.6").Contains((byte)14) && !bud5.PresetsFor("3.0.7.6").Contains((byte)0));
    Require(!bud5.PresetsFor("3.0.7.5").Contains((byte)14));
    Require(bud5.Gestures.Single(row => row.Type == 1).Label == "Double squeeze");
    Require(EarbudProfiles.ByName("Redmi Buds 6 Play")!.NoiseModes == 0);
});
Check("gesture records preserve an unsupported side and reject malformed records", () =>
{
    Require(EarbudProfiles.DecodeGestures([1, 8, 0xFF])[1] == ((byte)8, (byte)0xFF));
    Require(EarbudProfiles.DecodeGestures([1, 8]).Count == 0);
    Require(EarbudProfiles.DecodeGestures([1, 8, 0xFF, 1, 3, 4]).Count == 0);
});
Check("partial battery record and reported Bluetooth product identity", () =>
{
    var fields = Frames.ParseTlv([5, 3, 0x27, 0x17, 0x50, 0x9B, 3, 7, 96, 81]);
    var info = DeviceInfo.Parse(fields);
    Require(info.ProductIdentity == 0x2717509B);
    Require(info.Left?.Level == 96 && info.Right?.Level == 81 && info.Case is null);
});

var nonce = new byte[16];
var peerNonce = Enumerable.Repeat((byte)0xFF, 16).ToArray();
byte[] accepted = [2, (byte)'p', (byte)'a', (byte)'s', (byte)'s'];
byte[] answer = [1, .. Auth.ChallengeResponse(nonce)];
byte[] tail = Frames.Encode(4, 2, 7, []);
using (var link = new FragmentedPeer([.. answer, 0, .. peerNonce, .. accepted, .. tail]))
{
    await RawAuthentication.RunAsync(link, nonce, default);
    byte[] expected = [0, .. nonce, .. accepted, 1, .. Auth.ChallengeResponse(peerNonce)];
    Require(link.Written.SequenceEqual(expected));
    var remaining = new byte[tail.Length];
    await link.ReadExactlyAsync(remaining);
    Require(remaining.SequenceEqual(tail));
    Console.WriteLine("Passed: raw authentication, partial reads, and framed bytes after authentication");
}
foreach (byte[] invalid in new byte[][] { [.. accepted], [1, .. new byte[16]], [.. answer, .. accepted] })
{
    using var link = new FragmentedPeer(invalid);
    try
    {
        await RawAuthentication.RunAsync(link, nonce, default);
        throw new InvalidOperationException("Invalid authentication was accepted.");
    }
    catch (BudsException) { }
}
Console.WriteLine("Passed: raw authentication rejects invalid answers and out-of-order messages");
Check("connection history recognizes a previously seen pair after restart", () =>
{
    var history = new ReconnectHistory(null);
    Require(!history.IsReturning(0x100000000001));
    Require(history.IsReturning(0x100000000001));
    var restored = new ReconnectHistory(history.Snapshot());
    Require(restored.IsReturning(0x100000000001));
    Require(!restored.IsReturning(0x100000000002));
});
Check("connection history uses an installation-specific key and recovers from invalid data", () =>
{
    var first = new ReconnectHistory(null);
    var second = new ReconnectHistory(new RememberedEarbuds(new string('x', 64), []));
    Require(!first.IsReturning(0x100000000001));
    Require(!second.IsReturning(0x100000000001));
    Require(first.Snapshot().Devices.Single() != second.Snapshot().Devices.Single());
});
Console.WriteLine("17 checks passed.");

static void Check(string name, Action test)
{
    try { test(); }
    catch (Exception error) { throw new InvalidOperationException($"Failed: {name}", error); }
    Console.WriteLine($"Passed: {name}");
}

static void Require(bool condition)
{
    if (!condition) throw new InvalidOperationException("Assertion failed.");
}

sealed class FragmentedPeer(byte[] input) : Stream
{
    private readonly MemoryStream incoming = new(input, writable: false);
    private readonly MemoryStream outgoing = new();
    public byte[] Written => outgoing.ToArray();
    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => true;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override int Read(byte[] buffer, int offset, int count) => incoming.Read(buffer, offset, Math.Min(count, 2));
    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
        incoming.ReadAsync(buffer[..Math.Min(buffer.Length, 2)], cancellationToken);
    public override void Write(byte[] buffer, int offset, int count) => outgoing.Write(buffer, offset, count);
    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) =>
        outgoing.WriteAsync(buffer, cancellationToken);
    public override void Flush() => outgoing.Flush();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            incoming.Dispose();
            outgoing.Dispose();
        }
        base.Dispose(disposing);
    }
}
