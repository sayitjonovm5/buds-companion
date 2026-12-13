using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using RedmiBudsSettings.Protocol;

namespace BudsCompanion;

public abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Changed(string name = "") =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed record Choice(byte Value, string Label);

public sealed record DeviceOption(ulong? Address, string Label);

public sealed class GestureRow(GestureProfile gesture) : Observable
{
    public string Label => gesture.Label;
    public string LeftLabel => $"{Label}, left earbud";
    public string RightLabel => $"{Label}, right earbud";
    internal byte Type => gesture.Type;
    internal byte? SavedLeft { get; private set; }
    internal byte? SavedRight { get; private set; }
    public bool LeftAvailable => SavedLeft is not (null or 0xFF);
    public bool RightAvailable => SavedRight is not (null or 0xFF);
    public bool Available => LeftAvailable || RightAvailable;
    public IReadOnlyList<Choice> Actions { get; } = gesture.Actions.Select(value => DeviceViewModel.Actions[value]).ToArray();

    public Choice? Left { get; set; }
    public Choice? Right { get; set; }

    internal void Update(byte? left, byte? right)
    {
        SavedLeft = left;
        SavedRight = right;
        Left = Actions.FirstOrDefault(choice => choice.Value == left);
        Right = Actions.FirstOrDefault(choice => choice.Value == right);
        Changed();
    }
}

internal sealed record EarbudConnection(ulong Address, string Name, Battery? Left = null,
    Battery? Right = null, Battery? Case = null, int? HeadsetLevel = null);

public sealed class DeviceViewModel(DispatcherQueue dispatcher) : Observable, IDisposable
{
    private const byte EqualizerId = 0x07, GamingId = 0x2F, GestureId = 0x02, NoiseId = 0x0B;
    private static readonly string[] BatteryNames = ["Left earbud", "Right earbud", "Charging case"];
    private readonly CancellationTokenSource stop = new();
    private readonly SemaphoreSlim retry = new(0, 1);
    private static readonly DeviceOption Automatic = new(null, "Automatic");
    private readonly Dictionary<ulong, bool[]> deviceNotifications = new();
    private bool[] notified = new bool[3];
    private DeviceOption selectedDevice = Automatic;
    private CancellationTokenSource? activeAttempt;
    private EarbudProfile? profile;
    private readonly Battery?[] batteries = new Battery?[3];
    private BudsClient? client;
    private byte? savedEqualizer;
    private byte? savedGaming;
    private byte? savedNoise;
    private int? windowsLevel;
    private bool busy;
    private ulong? lastDevice;
    private readonly HashSet<ulong> windowsBatteryConnections = new();
    internal event Action<EarbudConnection>? EarbudsConnected;

    public event Action<string, string>? LowBattery;
    public bool AlertsEnabled { get; set; } = true;
    public string Status { get; private set; } = "Looking for earbuds";
    public string Detail { get; private set; } = "Checking paired Bluetooth devices…";
    public string Feedback { get; private set; } = "";
    public bool FeedbackVisible => Feedback.Length > 0;
    public bool Connected => client?.IsOpen == true;
    public bool CanEdit => Connected && !busy;
    public bool EqualizerAvailable => CanEdit && savedEqualizer.HasValue;
    public bool GamingAvailable => CanEdit && savedGaming.HasValue;
    public bool NoiseAvailable => CanEdit && savedNoise.HasValue;
    public bool SoundAvailable => EqualizerAvailable || GamingAvailable || NoiseAvailable;
    public bool CanSelectDevice => !busy;
    public string DeviceName { get; private set; } = "Xiaomi and Redmi earbuds";
    public string Compatibility { get; private set; } = "";
    public IReadOnlyList<DeviceOption> Devices { get; private set; } = [Automatic];
    public DeviceOption SelectedDevice
    {
        get => selectedDevice;
        set
        {
            if (value is null || selectedDevice.Address == value.Address) return;
            selectedDevice = value;
            activeAttempt?.Cancel();
            Refresh();
            Changed(nameof(SelectedDevice));
        }
    }
    public bool GesturesAvailable => CanEdit && Gestures.Any(row => row.Available);
    public Visibility ComponentBatteryVisibility => windowsLevel is null ? Visibility.Visible : Visibility.Collapsed;
    public Visibility WindowsBatteryVisibility => windowsLevel is null ? Visibility.Collapsed : Visibility.Visible;
    public string WindowsLevel => $"{windowsLevel}%";
    public double WindowsPercent => windowsLevel ?? 0;
    public string LeftLevel => Level(0);
    public string RightLevel => Level(1);
    public string CaseLevel => Level(2);
    public string LeftState => BatteryState(0);
    public string RightState => BatteryState(1);
    public string CaseState => BatteryState(2);
    public Visibility LeftMeter => BatteryMeter(0);
    public Visibility RightMeter => BatteryMeter(1);
    public Visibility CaseMeter => BatteryMeter(2);
    private Visibility BatteryMeter(int i) => batteries[i] is null ? Visibility.Collapsed : Visibility.Visible;

    public double LeftPercent => batteries[0]?.Level ?? 0;
    public double RightPercent => batteries[1]?.Level ?? 0;
    public double CasePercent => batteries[2]?.Level ?? 0;

    private static readonly IReadOnlyDictionary<byte, string> PresetLabels = new Dictionary<byte, string>
    {
        [0] = "Standard", [1] = "Vocal boost", [5] = "Bass boost", [6] = "Treble boost",
        [7] = "Volume boost", [11] = "Classic", [12] = "Audiophile", [13] = "Reduced bass",
        [14] = "Harman", [15] = "Harman Master", [21] = "Balanced"
    };
    internal static IReadOnlyDictionary<byte, Choice> Actions { get; } = new Dictionary<byte, Choice>
    {
        [0] = new(0, "Voice assistant"), [1] = new(1, "Play / pause"), [2] = new(2, "Previous track"),
        [3] = new(3, "Next track"), [4] = new(4, "Volume up"), [5] = new(5, "Volume down"),
        [6] = new(6, "Noise control"), [8] = new(8, "None"), [9] = new(9, "Take photo"),
        [10] = new(10, "Record audio"), [11] = new(11, "Volume control"),
        [12] = new(12, "Speech translation"), [13] = new(13, "Track control")
    };
    private static readonly Choice[] AllNoiseModes = [new(0, "Off"), new(1, "Noise cancellation"), new(2, "Transparency")];

    public IReadOnlyList<Choice> Presets { get; private set; } = [];
    public IReadOnlyList<Choice> NoiseModes { get; private set; } = [];
    public IReadOnlyList<GestureRow> Gestures { get; private set; } = [];
    public Choice? Equalizer { get; set; }
    public bool Gaming { get; set; }
    public Choice? Noise { get; set; }
    public string EqualizerHint => savedEqualizer.HasValue ? "Choose how your earbuds sound." : "No preset control available.";
    public string GamingHint => savedGaming.HasValue ? "Reduce audio delay while playing games." : "No gaming mode control available.";
    public string NoiseHint => savedNoise.HasValue ? "Control how much outside sound you hear." : "No noise control available.";
    public string GestureHint => Gestures.Any(row => row.Available)
        ? "Choose an action for each gesture on either earbud."
        : "No editable touch controls are available for the current device.";

    private string Level(int i) => batteries[i] is { } battery ? $"{battery.Level}%" : "—";
    private string BatteryState(int i) => batteries[i] switch
    {
        { Charging: true } => "Charging",
        { } => "Battery level",
        _ when Connected && i == 2 => "No case reading",
        _ => "Unavailable"
    };

    public async Task RunAsync()
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                var devices = Scan();
                var candidates = devices.Where(device => selectedDevice.Address is null || device.Raw == selectedDevice.Address)
                    .OrderByDescending(device => device.Connected)
                    .ThenByDescending(device => device.Raw == lastDevice)
                    .ThenByDescending(device => EarbudProfiles.ByName(device.Name)?.HardwareTested == true).ToArray();
                if (candidates.Length == 0)
                {
                    DeviceName = "Xiaomi and Redmi earbuds";
                    Status = selectedDevice.Address is null ? "Pair your earbuds" : "Selected device is unavailable";
                    Detail = "Check the device in Windows Bluetooth settings.";
                    Compatibility = "";
                    Changed();
                }
                foreach (var device in candidates)
                {
                    if (stop.IsCancellationRequested) break;
                    using var attempt = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                    activeAttempt = attempt;
                    try { await MonitorAsync(device, attempt.Token); }
                    catch (OperationCanceledException) when (attempt.IsCancellationRequested) { }
                    catch (BudsException error) when (!attempt.IsCancellationRequested)
                    {
                        Status = "Waiting for earbuds";
                        Detail = error.Message;
                        Changed();
                        if (await MonitorWindowsBatteryAsync(device, attempt.Token))
                            break;
                    }
                    catch (BudsException) when (attempt.IsCancellationRequested) { }
                    finally { activeAttempt = null; }
                    if (attempt.IsCancellationRequested) break;
                }
            }
            catch (Exception error) when (!stop.IsCancellationRequested)
            {
                Status = "Waiting for earbuds";
                Detail = error is BudsException ? error.Message : "Windows Bluetooth is currently unavailable.";
                Changed();
            }
            catch (Exception) when (stop.IsCancellationRequested) { }

            try { await retry.WaitAsync(TimeSpan.FromSeconds(5), stop.Token); }
            catch (OperationCanceledException) { break; }
        }
    }

    private PairedDevice[] Scan()
    {
        var devices = Bluetooth.PairedDevices().Where(device => EarbudProfiles.IsCandidate(device.Name))
            .OrderBy(device => device.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(device => device.Raw).ToArray();
        windowsBatteryConnections.RemoveWhere(address => !devices.Any(device => device.Raw == address && device.Connected));
        var duplicateNames = devices.GroupBy(device => device.Name, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        DeviceOption[] options = [Automatic, .. devices.Select(device => new DeviceOption(device.Raw,
            duplicateNames.Contains(device.Name) ? $"{device.Name} ({device.Raw & 0xFFFF:X4})" : device.Name))];
        if (selectedDevice.Address.HasValue && !options.Any(option => option.Address == selectedDevice.Address))
            options = [.. options, selectedDevice];
        if (!Devices.SequenceEqual(options))
        {
            Devices = options;
            selectedDevice = options.First(option => option.Address == selectedDevice.Address);
            Changed(nameof(Devices));
            Changed(nameof(SelectedDevice));
        }
        return devices;
    }

    private async Task MonitorAsync(PairedDevice device, CancellationToken cancellationToken)
    {
        DeviceName = EarbudProfiles.ByName(device.Name)?.Name ?? device.Name;
        Compatibility = "";
        Status = "Connecting";
        Detail = "Opening the Bluetooth control channel…";
        Changed();

        using var link = await BudsClient.ConnectAsync(device, cancellationToken);
        using var cancelLink = cancellationToken.Register(link.Dispose);
        cancellationToken.ThrowIfCancellationRequested();
        var info = await link.GetDeviceInfoAsync();
        cancellationToken.ThrowIfCancellationRequested();

        profile = EarbudProfiles.Resolve(device.Name, info.Name, info.ProductIdentity);
        Presets = (profile?.PresetsFor(info.Firmware) ?? []).Select(value => new Choice(value, PresetLabels[value])).ToArray();
        NoiseModes = AllNoiseModes.Take(profile?.NoiseModes ?? 0).ToArray();
        Gestures = (profile?.Gestures ?? []).Select(gesture => new GestureRow(gesture)).ToArray();
        DeviceName = profile?.Name ?? device.Name;
        bool hasControls = Presets.Count > 0 || NoiseModes.Count > 0 || Gestures.Count > 0 || profile?.Gaming == true;
        Compatibility = profile?.HardwareTested == true ? "Hardware tested" :
            hasControls ? "Community profile · Preview" : "Battery and firmware · Preview";
        if (profile is { ModelNumber.Length: > 0 }) Compatibility = $"{profile.ModelNumber} · {Compatibility}";
        client = link;
        lastDevice = device.Raw;
        if (!deviceNotifications.TryGetValue(device.Raw, out var alerts))
            deviceNotifications[device.Raw] = alerts = new bool[4];
        notified = alerts;

        var disconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        link.Disconnected += () => disconnected.TrySetResult();
        link.BatteryChanged += (left, right, chargingCase) =>
            dispatcher.TryEnqueue(() =>
            {
                if (ReferenceEquals(client, link)) UpdateBatteries(left, right, chargingCase);
            });

        try
        {
            ShowBattery(info);
            windowsBatteryConnections.Add(device.Raw);
            EarbudsConnected?.Invoke(new(device.Raw, DeviceName, info.Left, info.Right, info.Case));
            Changed();
            await ReadSettingsAsync(link);
            while (link.IsOpen && !cancellationToken.IsCancellationRequested)
            {
                using var cycle = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                var next = retry.WaitAsync(TimeSpan.FromSeconds(20), cycle.Token);
                if (await Task.WhenAny(next, disconnected.Task) == disconnected.Task)
                {
                    await cycle.CancelAsync();
                    break;
                }
                bool refreshSettings = await next;
                Scan();
                ShowBattery(await link.GetDeviceInfoAsync());
                if (refreshSettings && !busy)
                    await RunActionAsync(ReadSettingsAsync);
            }
        }
        finally
        {
            client = null;
            profile = null;
            Array.Clear(batteries);
            Presets = [];
            NoiseModes = [];
            Gestures = [];
            UpdateSound(null, null, null);
            Feedback = "";
            Compatibility = "";
            Status = "Waiting for earbuds";
            Detail = "Take the earbuds out of the case and connect them to Windows.";
            Changed();
        }
    }

    private async Task<bool> MonitorWindowsBatteryAsync(PairedDevice initial, CancellationToken cancellationToken)
    {
        try
        {
            for (int poll = 0; poll < 3; poll++)
            {
                if (cancellationToken.IsCancellationRequested) break;
                var device = Scan().FirstOrDefault(device => device.Raw == initial.Raw);
                int? value = device is not null ? WindowsBattery.Read(device) : null;
                if (value is null) break;
                windowsLevel = value;
                if (windowsBatteryConnections.Add(initial.Raw))
                    EarbudsConnected?.Invoke(new(initial.Raw, DeviceName, HeadsetLevel: value));
                Status = "Connected to Windows";
                Detail = "Windows battery reading";
                Compatibility = "Earbud controls are unavailable";
                if (!deviceNotifications.TryGetValue(initial.Raw, out var alerts))
                    deviceNotifications[initial.Raw] = alerts = new bool[4];
                if (value > 25) alerts[3] = false;
                if (value <= 20 && !alerts[3] && AlertsEnabled)
                {
                    alerts[3] = true;
                    LowBattery?.Invoke("Low earbud battery", $"{DeviceName} is at {value}%.");
                }
                Changed();
                if (await retry.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken)) break;
            }
            return windowsLevel.HasValue;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        finally
        {
            if (windowsLevel.HasValue)
            {
                windowsLevel = null;
                Status = "Checking control connection";
                Detail = "Looking for the earbud service…";
                Compatibility = "";
                Changed();
            }
        }
    }

    private void ShowBattery(DeviceInfo info)
    {
        Status = "Connected";
        Detail = info.Firmware is { } firmware ? $"Firmware {firmware}" : "Bluetooth control channel active";
        UpdateBatteries(info.Left, info.Right, info.Case);
    }

    private void UpdateBatteries(Battery? left, Battery? right, Battery? chargingCase)
    {
        batteries[0] = left;
        batteries[1] = right;
        batteries[2] = chargingCase;
        for (int i = 0; i < batteries.Length; i++)
        {
            if (batteries[i] is not { } battery) continue;
            if (battery.Level > 25) notified[i] = false;
            if (battery.Level > 20 || battery.Charging || notified[i] || !AlertsEnabled) continue;
            notified[i] = true;
            LowBattery?.Invoke("Low earbud battery", $"{BatteryNames[i]} is at {battery.Level}%.");
        }
        Changed(nameof(LeftLevel));
        Changed(nameof(RightLevel));
        Changed(nameof(CaseLevel));
        Changed(nameof(LeftState));
        Changed(nameof(RightState));
        Changed(nameof(CaseState));
        Changed(nameof(LeftMeter));
        Changed(nameof(RightMeter));
        Changed(nameof(CaseMeter));
        Changed(nameof(LeftPercent));
        Changed(nameof(RightPercent));
        Changed(nameof(CasePercent));
        Changed(nameof(Status));
        Changed(nameof(Detail));
        Changed(nameof(Connected));
    }

    private async Task ReadSettingsAsync(BudsClient link)
    {
        await ReadSoundAsync(link);
        await ReadGesturesAsync(link);
        Changed();
    }

    private async Task ReadSoundAsync(BudsClient link)
    {
        byte[] eq = Presets.Count > 0 ? await ReadOptionalAsync(link, EqualizerId) : [];
        byte[] game = profile?.Gaming == true ? await ReadOptionalAsync(link, GamingId) : [];
        byte[] noise = NoiseModes.Count > 0 ? await ReadOptionalAsync(link, NoiseId) : [];
        if (ReferenceEquals(client, link))
            UpdateSound(eq.Length == 1 ? eq[0] : null, game.Length == 1 && game[0] <= 1 ? game[0] : null,
                noise.Length >= 2 && NoiseModes.Any(mode => mode.Value == noise[0]) ? noise[0] : null);
    }

    private async Task ReadGesturesAsync(BudsClient link)
    {
        if (Gestures.Count == 0) return;
        byte[] gestures = await ReadOptionalAsync(link, GestureId);
        if (!ReferenceEquals(client, link)) return;
        var values = EarbudProfiles.DecodeGestures(gestures);
        foreach (var row in Gestures)
        {
            if (values.TryGetValue(row.Type, out var pair))
                row.Update(pair.Left, pair.Right);
            else
                row.Update(null, null);
        }
    }

    private static async Task<byte[]> ReadOptionalAsync(BudsClient link, byte id)
    {
        try { return await link.GetConfigAsync(id); }
        catch (BudsException) when (link.IsOpen) { return []; }
    }

    private void UpdateSound(byte? eq, byte? game, byte? noise)
    {
        savedEqualizer = eq;
        savedGaming = game;
        savedNoise = noise;
        Equalizer = Presets.FirstOrDefault(choice => choice.Value == eq);
        Gaming = game == 1;
        Noise = NoiseModes.FirstOrDefault(choice => choice.Value == noise);
    }

    public void Refresh()
    {
        if (retry.CurrentCount == 0) retry.Release();
    }

    public Task ApplySoundAsync() => RunActionAsync(async link =>
    {
        var equalizer = Equalizer?.Value;
        byte gaming = Gaming ? (byte)1 : (byte)0;
        if (savedEqualizer.HasValue && equalizer is byte preset && preset != savedEqualizer && Presets.Any(choice => choice.Value == preset))
            await SetAndVerifyAsync(link, EqualizerId, preset);
        if (savedGaming.HasValue && gaming != savedGaming)
            await SetAndVerifyAsync(link, GamingId, gaming);
        if (savedNoise.HasValue && Noise is { Value: var mode } && mode != savedNoise && NoiseModes.Any(choice => choice.Value == mode))
        {
            await link.RequestAsync(0x08, [2, 4, mode]);
            var actual = await link.GetConfigAsync(NoiseId);
            if (actual.Length < 2 || actual[0] != mode)
                throw new BudsException("The earbuds did not confirm the noise control change.");
        }
    }, ReadSoundAsync, "Sound settings saved.");

    public Task ApplyGesturesAsync() => RunActionAsync(async link =>
    {
        foreach (var row in Gestures.Where(row => row.Available))
        {
            if (row.LeftAvailable && row.Left is { Value: var left } && left != row.SavedLeft &&
                row.Actions.Any(action => action.Value == left))
                await SetGestureAsync(link, row.Type, left, leftSide: true);
            if (row.RightAvailable && row.Right is { Value: var right } && right != row.SavedRight &&
                row.Actions.Any(action => action.Value == right))
                await SetGestureAsync(link, row.Type, right, leftSide: false);
        }
    }, ReadGesturesAsync, "Touch controls saved.");

    private static async Task SetGestureAsync(BudsClient link, byte type, byte value, bool leftSide)
    {
        await link.SetConfigAsync(GestureId, leftSide ? [type, value, 0xFF] : [type, 0xFF, value]);
        var actual = EarbudProfiles.DecodeGestures(await link.GetConfigAsync(GestureId));
        if (!actual.TryGetValue(type, out var actions) || (leftSide ? actions.Left : actions.Right) != value)
            throw new BudsException("The earbuds did not confirm the touch control change.");
    }

    private static async Task SetAndVerifyAsync(BudsClient link, byte id, byte value)
    {
        await link.SetConfigAsync(id, [value]);
        var actual = await link.GetConfigAsync(id);
        if (actual.Length == 0 || actual[0] != value)
            throw new BudsException("The earbuds did not confirm the change.");
    }

    private async Task RunActionAsync(Func<BudsClient, Task> action, Func<BudsClient, Task>? reread = null, string? success = null)
    {
        if (busy || client is not { IsOpen: true } link) return;
        busy = true;
        Changed(nameof(CanEdit));
        Changed(nameof(EqualizerAvailable));
        Changed(nameof(GamingAvailable));
        Changed(nameof(SoundAvailable));
        Changed(nameof(NoiseAvailable));
        Changed(nameof(CanSelectDevice));
        Changed(nameof(GesturesAvailable));
        try
        {
            await action(link);
            if (success is not null) Feedback = success;
        }
        catch (BudsException error)
        {
            Feedback = error.Message;
        }
        finally
        {
            try
            {
                if (reread is not null && link.IsOpen) await reread(link);
            }
            catch (BudsException error) { Feedback = error.Message; }
            busy = false;
            Changed();
        }
    }

    public void Dispose()
    {
        stop.Cancel();
        client?.Dispose();
    }
}
