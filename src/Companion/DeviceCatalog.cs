using System;
using System.Collections.Generic;
using System.Linq;
using RedmiBudsSettings.Protocol;

namespace BudsCompanion;

public sealed class CatalogDevice
{
    internal CatalogDevice(EarbudProfile profile, string pairing, Uri guide)
    {
        Profile = profile;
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
    private static readonly Dictionary<string, (string Guide, string Pairing)> Details =
        new(StringComparer.Ordinal)
        {
            ["Redmi Buds 3"] = ("07673", CaseButton),
            ["Redmi Buds 3 Lite"] = ("07812", RemoveBuds),
            ["Redmi Buds 3 Pro"] = ("07675", CaseButton),
            ["Redmi Buds 4"] = ("11622", CaseButton),
            ["Redmi Buds 4 Lite"] = ("13662", OpenCase),
            ["Redmi Buds 4 Pro"] = ("113752", CaseButton),
            ["Redmi Buds 4 Active"] = ("32896",
                "Open the case with both earbuds inside. If they reconnect to another device, wear both earbuds and tap the touch area on both earbuds three times to enter pairing mode."),
            ["Redmi Buds 5"] = ("47605", CaseButton),
            ["Redmi Buds 5 Pro"] = ("https://www.mi.com/my/support/faq/details/KA-113761/", RemoveBuds),
            ["Redmi Buds 6"] = ("511267", CaseButton),
            ["Redmi Buds 6 Active"] = ("483402", CaseButton),
            ["Redmi Buds 6 Lite"] = ("237699", CaseButton),
            ["Redmi Buds 6 Play"] = ("309446",
                "Place both earbuds in the case and open the lid. Hold the button on the right side of the case for two seconds, until the white indicator flashes."),
            ["Redmi Buds 6 Pro"] = ("516443", CaseButton),
            ["Redmi Buds 8"] = ("705042", CaseButton),
            ["Redmi Buds 8 Active"] = ("673579", CaseButton),
            ["Redmi Buds 8 Lite"] = ("649332", CaseButton),
            ["Redmi Buds 8 Pro"] = ("666754", CaseButton),
            ["Xiaomi Buds 3"] = ("44184", CaseButton),
            ["Xiaomi Buds 3 Star Wars"] = ("44184",
                CaseButton + " Select the name Windows shows for your edition."),
            ["Xiaomi Buds 3T Pro"] = ("08497", CaseButton),
            ["Xiaomi Buds 4"] = ("https://www.mi.com/xiaomi-buds-4", OpenCase),
            ["Xiaomi Buds 4 Pro"] = ("12729", CaseButton),
            ["Xiaomi Buds 5"] = ("232744", CaseButton),
            ["Xiaomi Buds 5 Pro"] = ("539466", CaseButton),
            ["Xiaomi Buds 5 Pro Wi-Fi"] = ("539466",
                CaseButton + " Choose the Bluetooth entry for your earbuds."),
            ["Xiaomi Buds 6"] = ("703593", CaseButton),
            ["Xiaomi Clip"] = ("https://www.mi.com/co/support/faq/details/KA-1160608/", CaseButton),
            ["Xiaomi OpenWear Stereo"] = ("255363", CaseButton),
            ["Xiaomi OpenWear Stereo Pro"] = ("608149", CaseButton)
        };

    internal static IReadOnlyList<CatalogDevice> All { get; } = EarbudProfiles.All.Select(profile =>
    {
        var details = Details.GetValueOrDefault(profile.Name,
            (Guide: "https://www.mi.com/global/support/", Pairing: OpenCase));
        string guide = details.Guide.StartsWith("https://", StringComparison.Ordinal) ? details.Guide :
            $"https://www.mi.com/global/support/faq/details/KA-{details.Guide}/";
        return new CatalogDevice(profile, details.Pairing, new Uri(guide));
    }).ToArray();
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
