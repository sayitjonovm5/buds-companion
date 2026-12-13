using System;
using System.Collections.Generic;
using System.Linq;
using RedmiBudsSettings.Protocol;
using Windows.UI;

namespace BudsCompanion;

internal sealed record EarbudAppearance(EarbudShape Shape, uint Rgb)
{
    internal Color Color(double strength) => Windows.UI.Color.FromArgb(255,
        Channel(Rgb >> 16, strength), Channel(Rgb >> 8, strength), Channel(Rgb, strength));

    private static byte Channel(uint value, double strength) => (byte)Math.Min(255, (value & 255) * strength);
}

public sealed class CatalogDevice
{
    internal CatalogDevice(EarbudProfile profile, EarbudAppearance appearance, string pairing, Uri guide)
    {
        Profile = profile;
        Appearance = appearance;
        Pairing = pairing;
        Guide = guide;
        var features = new List<string>
        {
            profile.WindowsOnly ? "Headset battery via Windows" : "Battery and firmware"
        };
        if (profile.Equalizer.Count > 0) features.Add("EQ presets");
        if (profile.Gestures.Count > 0) features.Add("Touch controls");
        if (profile.Gaming) features.Add("Gaming mode");
        if (profile.NoiseModes > 0) features.Add(profile.NoiseModes > 2 ? "ANC and transparency" : "ANC");
        Features = string.Join(" · ", features);
    }

    internal EarbudProfile Profile { get; }
    internal EarbudAppearance Appearance { get; }
    public string Name => Profile.Name;
    public string Compatibility => (Profile.HardwareTested ? "Hardware tested" :
        Profile.WindowsOnly ? "Windows battery only" : "Preview") +
        (Profile.ModelNumber.Length == 0 ? "" : $" · {Profile.ModelNumber}");
    public string Features { get; }
    public string Pairing { get; }
    public string WindowsPairing => $"In Windows Bluetooth settings, choose Add device → Bluetooth → {Name}.";
    public Uri Guide { get; }
}

internal static class DeviceCatalog
{
    private const string CaseButton = "Leave both earbuds in the charging case with the lid open. Hold the case button for about two seconds until the indicator flashes.";
    private const string OpenCase = "Leave both earbuds in the case and open the lid. When the indicator flashes, the earbuds are ready to pair. If they reconnect to another device, disconnect them there and try again.";
    private const string RemoveBuds = "Open the charging case and remove both earbuds. Look for a flashing earbud indicator. If they reconnect to another device, disconnect them there and try again.";
    private const uint Ivory = 0xE3E2DF, Silver = 0xAAB3BF, Graphite = 0x505661, Blue = 0x87A3D4,
        Violet = 0xB1A5C6, Sand = 0xBDB098, Green = 0x9BB6AA, Pink = 0xD5B7C4;

    internal static EarbudAppearance DefaultAppearance { get; } = new(EarbudShape.Compact, Ivory);

    private static readonly Dictionary<string, (EarbudShape Shape, uint Color, string Guide, string Pairing)> Details =
        new(StringComparer.Ordinal)
        {
            ["Redmi Buds 3"] = (EarbudShape.Stem, Ivory, "07673", CaseButton),
            ["Redmi Buds 3 Lite"] = (EarbudShape.Compact, Graphite, "07812", RemoveBuds),
            ["Redmi Buds 3 Pro"] = (EarbudShape.Compact, Silver, "07675", CaseButton),
            ["Redmi Buds 4"] = (EarbudShape.Compact, Blue, "11622", CaseButton),
            ["Redmi Buds 4 Lite"] = (EarbudShape.Stem, Ivory, "13662", OpenCase),
            ["Redmi Buds 4 Pro"] = (EarbudShape.Stem, Graphite, "113752", CaseButton),
            ["Redmi Buds 4 Active"] = (EarbudShape.Stem, Graphite, "32896",
                "Open the case with both earbuds inside. If they reconnect to another device, wear both earbuds and tap the touch area on both earbuds three times to enter pairing mode."),
            ["Redmi Buds 5"] = (EarbudShape.Stem, Violet, "47605", CaseButton),
            ["Redmi Buds 5 Pro"] = (EarbudShape.Stem, Pink, "https://www.mi.com/my/support/faq/details/KA-113761/", RemoveBuds),
            ["Redmi Buds 6"] = (EarbudShape.Stem, Green, "511267", CaseButton),
            ["Redmi Buds 6 Active"] = (EarbudShape.Stem, Blue, "483402", CaseButton),
            ["Redmi Buds 6 Lite"] = (EarbudShape.Stem, Violet, "237699", CaseButton),
            ["Redmi Buds 6 Play"] = (EarbudShape.Compact, Ivory, "309446",
                "Place both earbuds in the case and open the lid. Hold the button on the right side of the case for two seconds, until the white indicator flashes."),
            ["Redmi Buds 6 Pro"] = (EarbudShape.Stem, Sand, "516443", CaseButton),
            ["Redmi Buds 8"] = (EarbudShape.Stem, Ivory, "705042", CaseButton),
            ["Redmi Buds 8 Active"] = (EarbudShape.Stem, Blue, "673579", CaseButton),
            ["Redmi Buds 8 Lite"] = (EarbudShape.Stem, Violet, "649332", CaseButton),
            ["Redmi Buds 8 Pro"] = (EarbudShape.Stem, Graphite, "666754", CaseButton),
            ["Xiaomi Buds 3"] = (EarbudShape.Stem, Ivory, "44184", CaseButton),
            ["Xiaomi Buds 3 Star Wars"] = (EarbudShape.Stem, Ivory, "44184",
                CaseButton + " Select the name Windows shows for your edition."),
            ["Xiaomi Buds 3T Pro"] = (EarbudShape.Stem, Green, "08497", CaseButton),
            ["Xiaomi Buds 4"] = (EarbudShape.Stem, Green, "https://www.mi.com/xiaomi-buds-4", OpenCase),
            ["Xiaomi Buds 4 Pro"] = (EarbudShape.Stem, Sand, "12729", CaseButton),
            ["Xiaomi Buds 5"] = (EarbudShape.Stem, Silver, "232744", CaseButton),
            ["Xiaomi Buds 5 Pro"] = (EarbudShape.Stem, Sand, "539466", CaseButton),
            ["Xiaomi Buds 5 Pro Wi-Fi"] = (EarbudShape.Stem, Graphite, "539466",
                CaseButton + " Choose the Bluetooth entry for your earbuds."),
            ["Xiaomi Buds 6"] = (EarbudShape.Stem, Silver, "703593", CaseButton),
            ["Xiaomi Clip"] = (EarbudShape.Clip, Sand, "https://www.mi.com/co/support/faq/details/KA-1160608/", CaseButton),
            ["Xiaomi OpenWear Stereo"] = (EarbudShape.Open, Sand, "255363", CaseButton),
            ["Xiaomi OpenWear Stereo Pro"] = (EarbudShape.Open, Silver, "608149", CaseButton)
        };

    internal static IReadOnlyList<CatalogDevice> All { get; } = EarbudProfiles.All.Select(profile =>
    {
        var details = Details.GetValueOrDefault(profile.Name,
            (Shape: DefaultAppearance.Shape, Color: Ivory, Guide: "https://www.mi.com/global/support/", Pairing: OpenCase));
        string guide = details.Guide.StartsWith("https://", StringComparison.Ordinal) ? details.Guide :
            $"https://www.mi.com/global/support/faq/details/KA-{details.Guide}/";
        return new CatalogDevice(profile, new(details.Shape, details.Color), details.Pairing, new Uri(guide));
    }).ToArray();

    internal static CatalogDevice? Find(string name)
    {
        var profile = EarbudProfiles.ByName(name);
        return All.FirstOrDefault(device => device.Profile == profile);
    }
}

internal sealed class DeviceCatalogViewModel : Observable
{
    public IReadOnlyList<CatalogDevice> Models { get; private set; } = DeviceCatalog.All;
    public Microsoft.UI.Xaml.Visibility NoMatches => Models.Count == 0 ?
        Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;

    internal void Search(string query)
    {
        var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Models = DeviceCatalog.All.Where(device => words.All(word =>
            device.Name.Contains(word, StringComparison.OrdinalIgnoreCase) ||
            device.Profile.ModelNumber.Contains(word, StringComparison.OrdinalIgnoreCase) ||
            device.Profile.Aliases?.Any(alias => alias.Contains(word, StringComparison.OrdinalIgnoreCase)) == true)).ToArray();
        Changed(nameof(Models));
        Changed(nameof(NoMatches));
    }
}
