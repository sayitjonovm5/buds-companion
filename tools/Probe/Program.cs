using RedmiBudsSettings.Protocol;

var requestedName = args.FirstOrDefault(argument => !argument.StartsWith("--", StringComparison.Ordinal));
var buds = Bluetooth.PairedDevices().Where(device => EarbudProfiles.IsCandidate(device.Name))
    .Where(device => requestedName is null || string.Equals(device.Name, requestedName, StringComparison.OrdinalIgnoreCase))
    .OrderByDescending(device => EarbudProfiles.ByName(device.Name)?.HardwareTested == true).ToArray();
if (args.Contains("--list"))
{
    foreach (var device in buds)
    {
        var profile = EarbudProfiles.ByName(device.Name);
        int? level = WindowsBattery.Read(device);
        var percentage = level.HasValue ? $"{level.Value}%" : "unavailable";
        Console.WriteLine($"{device.Name} | {profile?.ModelNumber ?? "Unknown model"} | Windows connected: {device.Connected} | Windows battery: {percentage}");
    }
    return 0;
}

if (args.Contains("--matrix"))
{
    Console.WriteLine("| Model | Hardware ID | VID:PID | Profiles |");
    Console.WriteLine("| --- | --- | --- | --- |");
    foreach (var profile in EarbudProfiles.All)
    {
        string id = profile.ProductIdentity == 0 ? "—" : $"{profile.ProductIdentity >> 16:X4}:{profile.ProductIdentity & 0xFFFF:X4}";
        List<string> features = profile.WindowsOnly ? ["Windows battery"] : ["Battery and firmware"];
        if (profile.Equalizer.Count > 0) features.Add("EQ");
        if (profile.Gaming) features.Add("Gaming");
        if (profile.Gestures.Count > 0) features.Add("Gestures");
        if (profile.NoiseModes > 0) features.Add(profile.NoiseModes == 3 ? "ANC / transparency" : "ANC");
        Console.WriteLine($"| {profile.Name} | {profile.ModelNumber} | {id} | {string.Join(", ", features)} |");
    }
    return 0;
}

if (buds.Length == 0)
{
    Console.Error.WriteLine("No matching Xiaomi or Redmi earbuds were found in Windows Bluetooth.");
    return 1;
}
try
{
    using var client = await BudsClient.ConnectAsync(buds[0]);
    var info = await client.GetDeviceInfoAsync();
    var profile = EarbudProfiles.Resolve(buds[0].Name, info.Name, info.ProductIdentity);
    Console.WriteLine($"Transport: {client.Route.Name}. Model: {profile?.Name ?? buds[0].Name}. Hardware model: {profile?.ModelNumber ?? "unknown"}.");
    if (info.ProductIdentity is uint product)
        Console.WriteLine($"Reported VID/PID: {product >> 16:X4}:{product & 0xFFFF:X4}");
    Console.WriteLine($"Authenticated RFCOMM session with {info.Name} (firmware {info.Firmware}).");
    static string Level(Battery? battery) => battery is null ? "unavailable" :
        $"{battery.Level}%{(battery.Charging ? " (charging)" : "")}";
    Console.WriteLine($"Left {Level(info.Left)}, Right {Level(info.Right)}, Case {Level(info.Case)}");
    foreach (var (label, id) in new (string, byte)[] { ("EQ", 7), ("Gaming", 0x2F), ("Gestures", 2) })
    {
        try { Console.WriteLine($"{label} {Convert.ToHexString(await client.GetConfigAsync(id))}"); }
        catch (BudsException error) when (client.IsOpen) { Console.WriteLine($"{label} unavailable: {error.Message}"); }
    }
    if (args.Contains("--verify-writes"))
    {
        if (profile?.HardwareTested != true)
            throw new InvalidOperationException("Write verification is limited to Redmi Buds 6 Play.");
        await VerifyByteAsync(client, "Equalizer", 7, current => current == 0 ? (byte)5 : (byte)0);
        await VerifyByteAsync(client, "Gaming mode", 0x2F, current => (byte)(current ^ 1));
        await VerifyGestureAsync(client, left: true);
        await VerifyGestureAsync(client, left: false);
    }
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine(error);
    return 1;
}


static async Task VerifyByteAsync(BudsClient client, string label, byte id, Func<byte, byte> alternate)
{
    byte original = (await client.GetConfigAsync(id)).Single();
    byte temporary = alternate(original);
    try
    {
        await client.SetConfigAsync(id, [temporary]);
        Require((await client.GetConfigAsync(id)).SequenceEqual(new[] { temporary }), label);
    }
    finally
    {
        await client.SetConfigAsync(id, [original]);
        Require((await client.GetConfigAsync(id)).SequenceEqual(new[] { original }), $"{label} restore");
        Console.WriteLine($"{label}: original value {original} restored and verified.");
    }
}

static async Task VerifyGestureAsync(BudsClient client, bool left)
{
    const byte id = 2, doubleTap = 1;
    byte[] original = await client.GetConfigAsync(id);
    int row = Enumerable.Range(0, original.Length / 3).Select(index => index * 3)
        .Single(index => original[index] == doubleTap);
    int side = row + (left ? 1 : 2);
    byte temporary = original[side] == 1 ? (byte)3 : (byte)1;
    string label = left ? "Left double tap" : "Right double tap";
    byte[] expected = (byte[])original.Clone();
    expected[side] = temporary;
    try
    {
        await client.SetConfigAsync(id, left ? [doubleTap, temporary, 0xFF] : [doubleTap, 0xFF, temporary]);
        Require((await client.GetConfigAsync(id)).SequenceEqual(expected), label);
    }
    finally
    {
        await client.SetConfigAsync(id, [doubleTap, original[row + 1], original[row + 2]]);
        Require((await client.GetConfigAsync(id)).SequenceEqual(original), $"{label} restore");
        Console.WriteLine($"{label}: original mapping restored and verified.");
    }
}

static void Require(bool condition, string label)
{
    if (!condition) throw new InvalidOperationException($"{label} read-back did not match.");
}


