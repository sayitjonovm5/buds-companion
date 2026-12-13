#if BUDS_MSIX_HARDWARE_CHECK
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.Storage;

namespace BudsCompanion;

internal static class MsixHardwareCheck
{
    public static async Task RunIfRequestedAsync(DeviceViewModel viewModel)
    {
        string folder = ApplicationData.Current.LocalFolder.Path;
        string request = Path.Combine(folder, "run-hardware-check");
        if (!File.Exists(request)) return;
        File.Delete(request);

        string result = Path.Combine(folder, "hardware-check.json");
        try
        {
            var deadline = DateTimeOffset.Now.AddSeconds(40);
            while (DateTimeOffset.Now < deadline &&
                !(viewModel.Connected && viewModel.DeviceName == "Redmi Buds 6 Play" &&
                  viewModel.EqualizerAvailable && viewModel.GamingAvailable && viewModel.GesturesAvailable))
                await Task.Delay(200);

            if (!viewModel.Connected || viewModel.DeviceName != "Redmi Buds 6 Play" ||
                !viewModel.EqualizerAvailable || !viewModel.GamingAvailable || !viewModel.GesturesAvailable ||
                viewModel.Equalizer is not { } original)
                throw new InvalidOperationException($"{viewModel.Status}. {viewModel.Detail}");

            var changed = viewModel.Presets.First(preset => preset.Value != original.Value);
            bool writeConfirmed;
            bool restoreConfirmed = false;
            try
            {
                viewModel.Equalizer = changed;
                await viewModel.ApplySoundAsync();
                writeConfirmed = viewModel.Equalizer?.Value == changed.Value;
            }
            finally
            {
                viewModel.Equalizer = original;
                await viewModel.ApplySoundAsync();
                restoreConfirmed = viewModel.Equalizer?.Value == original.Value && viewModel.Feedback == "Sound settings saved.";
            }

            await File.WriteAllTextAsync(result, JsonSerializer.Serialize(new
            {
                Package = Package.Current.Id.FullName,
                Model = viewModel.DeviceName,
                Firmware = viewModel.Detail,
                Left = viewModel.LeftLevel,
                Right = viewModel.RightLevel,
                Case = viewModel.CaseState,
                OriginalEqualizer = original.Label,
                TemporaryEqualizer = changed.Label,
                EqualizerWriteConfirmed = writeConfirmed,
                EqualizerRestored = restoreConfirmed,
                GamingEnabled = viewModel.Gaming,
                TouchGestures = viewModel.Gestures.Count(row => row.Available)
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception error)
        {
            await File.WriteAllTextAsync(result, JsonSerializer.Serialize(new { Error = error.Message }));
        }
    }
}
#endif
