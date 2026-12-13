namespace RedmiBudsSettings.Protocol;

public sealed record GestureProfile(byte Type, string Label, IReadOnlyList<byte> Actions);

public sealed record EarbudProfile(
    string Name, string ModelNumber, string CatalogId, uint ProductIdentity,
    IReadOnlyList<byte> Equalizer, IReadOnlyList<GestureProfile> Gestures, bool Gaming = false,
    bool Fd2dOnly = false, IReadOnlyList<string>? Aliases = null, byte NoiseModes = 0, bool WindowsOnly = false)
{
    public bool HardwareTested => CatalogId == "miwear.headphone.n79bg";

    public IReadOnlyList<byte> PresetsFor(string? firmware) =>
        CatalogId == "miwear.headphone.n75g" && firmware == "3.0.7.6"
            ? [14, 1, 6, 11, 13]
            : Equalizer;
}

public static class EarbudProfiles
{
    private static GestureProfile Tap(byte type, params byte[] actions) =>
        new(type, type switch
        {
            4 => "Single tap", 1 => "Double tap", 2 => "Triple tap",
            3 => "Press and hold", 5 => "Swipe", _ => throw new ArgumentOutOfRangeException(nameof(type))
        }, actions);

    private static GestureProfile Squeeze(byte type, params byte[] actions) =>
        new(type, type == 1 ? "Double squeeze" : "Triple squeeze", actions);

    // Model numbers, product IDs and supported options from the cited public catalogs.
    public static IReadOnlyList<EarbudProfile> All { get; } =
    [
        new("Redmi Buds 3", "M2104E1", "", 0, [], [], WindowsOnly: true),
        new("Redmi Buds 3 Lite", "M2110E1", "", 0, [], [], WindowsOnly: true),
        new("Redmi Buds 3 Pro", "TWSEJ01ZM", "", 0,
            [], [], Fd2dOnly: true, Aliases: ["Redmi AirDots 3 Pro", "Redmi AirDots 3 Pro 原神版"]),
        new("Redmi Buds 4", "M2137E1", "miwear.headphone.l77g", 0x27175037,
            [], [Tap(1, 1, 2, 3), Tap(2, 2, 3, 4, 5), Tap(3, 0, 6)], NoiseModes: 3),
        new("Redmi Buds 4 Lite", "M2231E1", "", 0, [], [], WindowsOnly: true),
        new("Redmi Buds 4 Pro", "M2132E1", "miwear.headphone.l76g", 0x5A4DEA0F,
            [], [Tap(1, 1, 2, 3), Tap(2, 2, 3, 4, 5), Tap(3, 0, 6)], NoiseModes: 3),
        new("Redmi Buds 4 Active", "M2232E1", "miwear.headphone.m79arg", 0x2717505F,
            [], [], Gaming: true),
        new("Redmi Buds 5", "M2316E1", "miwear.headphone.n77g", 0x27175075,
            [0, 1, 5, 6], [Tap(4, 8, 1, 2, 3, 4, 5), Tap(1, 1, 2, 3), Tap(2, 2, 3, 4, 5), Tap(3, 0, 6)], NoiseModes: 3),
        new("Redmi Buds 5 Pro", "M2317E1", "miwear.headphone.n76g", 0x2717506D,
            [0, 1, 5, 6], [Tap(4, 8, 1, 2, 3, 4, 5), Tap(1, 1, 2, 3, 4, 5), Tap(2, 1, 2, 3, 4, 5), Tap(3, 0, 6)], NoiseModes: 3),
        new("Redmi Buds 6", "M2429E1", "miwear.headphone.o77g", 0x271750A0,
            [0, 1, 5, 6], [Tap(4, 8, 1, 2, 3, 4, 5, 9), Tap(1, 8, 1, 2, 3, 4, 5), Tap(2, 8, 1, 2, 3, 4, 5), Tap(3, 0, 6, 9)], NoiseModes: 3),
        new("Redmi Buds 6 Active", "M2344E1", "miwear.headphone.n79g", 0x27175089,
            [0, 1, 5, 6, 7], [Tap(4, 8, 1, 2, 3, 4, 5, 9), Tap(1, 8, 1, 2, 3, 4, 5), Tap(2, 8, 1, 2, 3, 4, 5), Tap(3, 0, 9)]),
        new("Redmi Buds 6 Lite", "M2349E1", "miwear.headphone.n79ag", 0x2717508B,
            [0, 1, 5, 6], [Tap(4, 8, 1, 2, 3, 4, 5), Tap(1, 8, 1, 2, 3, 4, 5), Tap(2, 8, 1, 2, 3, 4, 5), Tap(3, 0, 6)], NoiseModes: 3),
        new("Redmi Buds 6 Play", "M2420E1", "miwear.headphone.n79bg", 0x2717509B,
            [0, 1, 5, 6, 7], [Tap(4, 8, 1, 2, 3, 4, 5, 0), Tap(1, 8, 1, 2, 3, 4, 5, 0), Tap(2, 8, 1, 2, 3, 4, 5, 0), Tap(3, 8, 1, 2, 3, 4, 5, 0)], Gaming: true),
        new("Redmi Buds 6 Pro", "M2430E1", "miwear.headphone.o76gl", 0x2717509E,
            [0, 1, 5, 6], [Tap(4, 8, 1, 2, 3, 4, 5), Tap(1, 8, 1, 2, 3, 4, 5), Tap(2, 8, 1, 2, 3, 4, 5), Tap(3, 0, 6), Tap(5, 8, 11)], NoiseModes: 3),
        new("Redmi Buds 8", "M2544E1", "miwear.headphone.p77g", 0x271750F3,
            [21, 1, 5, 6, 7], [Tap(4, 8, 1, 2, 3, 4, 5, 9), Tap(1, 8, 1, 2, 3, 4, 5), Tap(2, 8, 1, 2, 3, 4, 5), Tap(3, 8, 0, 6, 9)], NoiseModes: 3),
        new("Redmi Buds 8 Active", "M2537E1", "miwear.headphone.p79g", 0x271750E2,
            [21, 1, 5, 6, 7], [Tap(4, 8, 1, 2, 3, 4, 5), Tap(1, 8, 1, 2, 3, 4, 5), Tap(2, 8, 1, 2, 3, 4, 5), Tap(3, 0, 8)]),
        new("Redmi Buds 8 Lite", "M2539E1", "miwear.headphone.p79ag", 0x271750EF,
            [21, 1, 5, 6, 7], [Tap(4, 8, 1, 2, 3, 4, 5), Tap(1, 8, 1, 2, 3, 4, 5), Tap(2, 8, 1, 2, 3, 4, 5), Tap(3, 8, 0, 6)], NoiseModes: 3),
        new("Redmi Buds 8 Pro", "M2535E1", "miwear.headphone.p76gl", 0x271750E5,
            [0, 1, 5, 6], [Tap(4, 8, 1, 2, 3, 4, 5), Tap(1, 8, 1, 2, 3, 4, 5), Tap(2, 8, 1, 2, 3, 4, 5), Tap(3, 8, 0, 6), Tap(5, 8, 11)], NoiseModes: 3),
        new("Xiaomi Buds 3", "M2111E1", "miwear.headphone.k75g", 0x2717502B,
            [], [Squeeze(1, 3, 4), Squeeze(2, 2, 5), Tap(3, 0, 6)], NoiseModes: 3),
        new("Xiaomi Buds 3 Star Wars", "M2111E1", "miwear.headphone.k75sg", 0x2717505A,
            [], [Squeeze(1, 3, 4), Squeeze(2, 2, 5), Tap(3, 0, 6)], NoiseModes: 3),
        new("Xiaomi Buds 3T Pro", "M2115E1", "miwear.headphone.k73ag", 0x2717502D,
            [], [Squeeze(1, 3, 4), Squeeze(2, 2, 5), Tap(3, 0, 6)], NoiseModes: 3),
        new("Xiaomi Buds 4", "", "", 0,
            [], []),
        new("Xiaomi Buds 4 Pro", "M2126E1", "miwear.headphone.l71g", 0x2717503B,
            [0, 1, 5, 6, 11, 12], [Tap(4, 1), Squeeze(1, 3, 4), Squeeze(2, 2, 5), Tap(3, 0, 6)], NoiseModes: 3),
        new("Xiaomi Buds 5", "M2341E1", "miwear.headphone.n75g", 0x27175082,
            [0, 1, 6, 11, 13], [Tap(4, 8, 1, 2, 3, 4, 5, 9), Squeeze(1, 8, 1, 2, 3, 4, 5, 10), Squeeze(2, 8, 1, 2, 3, 4, 5, 10), Tap(3, 0, 6, 9, 10)], NoiseModes: 2),
        new("Xiaomi Buds 5 Pro", "M2437E1", "miwear.headphone.o71btg", 0x271750B4,
            [14, 15, 13, 6, 1, 12], [Tap(4, 8, 1, 2, 3, 4, 5, 9), Squeeze(1, 8, 1, 2, 3, 4, 5, 10), Squeeze(2, 8, 1, 2, 3, 4, 5, 10), Tap(3, 0, 6, 9, 10), Tap(5, 8, 11)], NoiseModes: 3),
        new("Xiaomi Buds 5 Pro Wi-Fi", "M2438E1", "miwear.headphone.o71g", 0x271750AC,
            [14, 15, 13, 6, 1, 12], [Tap(4, 8, 1, 2, 3, 4, 5, 9), Squeeze(1, 8, 1, 2, 3, 4, 5, 10), Squeeze(2, 8, 1, 2, 3, 4, 5, 10), Tap(3, 0, 6, 9, 10), Tap(5, 8, 11)], Aliases: ["Xiaomi Buds 5 Pro WiFi"], NoiseModes: 3),
        new("Xiaomi Buds 6", "M2540E1", "miwear.headphone.p75g", 0x271750EB,
            [21, 14, 15, 13, 1, 6], [Tap(4, 8, 1, 2, 3, 4, 5, 9), Squeeze(1, 8, 1, 2, 3, 4, 5, 10), Squeeze(2, 8, 1, 2, 3, 4, 5, 10), Tap(3, 8, 0, 6, 9, 10, 12), Tap(5, 8, 11, 13)], NoiseModes: 2),
        new("Xiaomi Clip", "M2529E1", "", 0, [], []),
        new("Xiaomi OpenWear Stereo", "M2319E1", "miwear.headphone.n74ag", 0x27175080,
            [0, 1, 6], [Tap(4, 8, 1, 2, 3, 4, 5, 9), Tap(1, 8, 1, 2, 3, 4, 5), Tap(2, 8, 1, 2, 3, 4, 5), Tap(3, 0, 6, 9)]),
        new("Xiaomi OpenWear Stereo Pro", "M2503E1", "miwear.headphone.o74g", 0x271750D7,
            [21, 14, 15, 1, 6], [Tap(4, 8, 1, 2, 3, 4, 5), Tap(1, 8, 1, 2, 3, 4, 5), Tap(2, 8, 1, 2, 3, 4, 5, 10), Tap(3, 0, 8, 10)]),
    ];

    private static string Key(string text) => new(text.Normalize().Where(char.IsLetterOrDigit)
        .Select(char.ToUpperInvariant).ToArray());

    public static EarbudProfile? ByName(string name)
    {
        var key = Key(name);
        return All.FirstOrDefault(profile => Key(profile.Name) == key ||
            profile.Aliases?.Any(alias => Key(alias) == key) == true);
    }

    public static EarbudProfile? Resolve(string bluetoothName, string? reportedName, uint? productIdentity)
    {
        if (productIdentity is > 0)
        {
            var identified = All.FirstOrDefault(profile => profile.ProductIdentity == productIdentity);
            if (identified is not null) return identified;
            // An unfamiliar hardware revision can still report battery and firmware.
            var named = ByName(reportedName ?? "") ?? ByName(bluetoothName);
            return named?.ProductIdentity == 0 ? named : null;
        }
        return ByName(reportedName ?? "") ?? ByName(bluetoothName);
    }

    public static bool IsCandidate(string name)
    {
        if (ByName(name) is not null) return true;
        var key = Key(name);
        return key.StartsWith("REDMIBUDS", StringComparison.Ordinal) ||
            key.StartsWith("XIAOMIBUDS", StringComparison.Ordinal) ||
            key.StartsWith("XIAOMIOPENWEAR", StringComparison.Ordinal) ||
            key.StartsWith("REDMIAIRDOTS", StringComparison.Ordinal) ||
            key.StartsWith("MITRUEWIRELESSEARBUDS", StringComparison.Ordinal) ||
            key.StartsWith("MITRUEWIRELESSEARPHONES", StringComparison.Ordinal) ||
            key.StartsWith("XIAOMICLIP", StringComparison.Ordinal) ||
            key.StartsWith("小米耳机", StringComparison.Ordinal) || key.StartsWith("红米耳机", StringComparison.Ordinal);
    }

    public static IReadOnlyDictionary<byte, (byte Left, byte Right)> DecodeGestures(ReadOnlySpan<byte> value)
    {
        var result = new Dictionary<byte, (byte Left, byte Right)>();
        if (value.Length % 3 != 0) return result;
        for (int i = 0; i < value.Length; i += 3)
            if (!result.TryAdd(value[i], (value[i + 1], value[i + 2])))
                return new Dictionary<byte, (byte Left, byte Right)>();
        return result;
    }
}



