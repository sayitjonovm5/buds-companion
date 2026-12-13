using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using RedmiBudsSettings.Protocol;
using Forms = System.Windows.Forms;

namespace BudsCompanion;

public sealed partial class MainWindow : Window
{
    private readonly DeviceViewModel viewModel;
    private readonly Forms.NotifyIcon tray;
    private readonly Forms.ContextMenuStrip trayMenu;
    private readonly Icon? customIcon;
    private Preferences preferences;
    private readonly ReconnectHistory reconnectHistory;
    private readonly BluetoothConnections bluetoothConnections;
    private ReconnectPopup? reconnectPopup;
    private bool settingsReady;
    private bool exiting;
    private bool updatingStartup = true;

    public MainWindow()
    {
        InitializeComponent();
        Title = "Buds Companion";
        SystemBackdrop = new MicaBackdrop();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBar);
        Root.ActualThemeChanged += (_, _) => UpdateCaptionButtons();
        var scale = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)) / 96.0;
        AppWindow.Resize(new Windows.Graphics.SizeInt32((int)(942 * scale), (int)(680 * scale)));

        viewModel = new DeviceViewModel(DispatcherQueue);
        Root.DataContext = viewModel;
        Navigation.SelectedItem = OverviewItem;

        preferences = DesktopSettings.Load();
        reconnectHistory = new ReconnectHistory(preferences.ReconnectHistory);
        bluetoothConnections = new BluetoothConnections(DispatcherQueue, OnBluetoothConnected);
        viewModel.BatteryRead += reading => reconnectPopup?.UpdateBattery(reading);
        ThemePicker.SelectedIndex = preferences.Theme switch { "Light" => 1, "Dark" => 2, _ => 0 };
        SetTheme(preferences.Theme);
        UpdateCaptionButtons();
        AlertsToggle.IsOn = viewModel.AlertsEnabled = preferences.BatteryAlerts;
        StartupToggle.IsEnabled = false;
        settingsReady = true;

        trayMenu = new Forms.ContextMenuStrip();
        trayMenu.Items.Add("Open Buds Companion", null, (_, _) => ShowWindow());
        trayMenu.Items.Add("Refresh device", null, (_, _) => viewModel.Refresh());
        trayMenu.Items.Add(new Forms.ToolStripSeparator());
        trayMenu.Items.Add("Exit", null, (_, _) => ExitFromTray());

        using var iconStream = typeof(MainWindow).Assembly.GetManifestResourceStream("BudsCompanion.AppIcon");
        if (iconStream is not null) customIcon = new Icon(iconStream);
        tray = new Forms.NotifyIcon
        {
            Icon = customIcon ?? SystemIcons.Information,
            Text = "Buds Companion",
            ContextMenuStrip = trayMenu,
            Visible = true
        };
        tray.MouseClick += (_, args) =>
        {
            if (args.Button == Forms.MouseButtons.Left) ShowWindow();
        };
        tray.BalloonTipClicked += (_, _) => ShowWindow();
        viewModel.LowBattery += (title, message) => tray.ShowBalloonTip(7000, title, message, Forms.ToolTipIcon.Warning);

        AppWindow.Closing += (_, args) =>
        {
            if (exiting) return;
            args.Cancel = true;
            AppWindow.Hide();
        };
        Closed += (_, _) =>
        {
            bluetoothConnections.Dispose();
            viewModel.Dispose();
            reconnectPopup?.Close();
            tray.Dispose();
            trayMenu.Dispose();
            customIcon?.Dispose();
        };
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint window);

    public void Start(bool background)
    {
        if (!background) ShowWindow();
        PrepareReconnectPopup();
        bluetoothConnections.Start();
        _ = viewModel.RunAsync();
        _ = InitializeStartupAsync();
#if BUDS_MSIX_HARDWARE_CHECK
        _ = MsixHardwareCheck.RunIfRequestedAsync(viewModel);
#endif
    }

    public void ShowWindow()
    {
        AppWindow.Show();
        Activate();
    }

    private void PrepareReconnectPopup()
    {
        if (reconnectPopup is not null) return;
        reconnectPopup = new ReconnectPopup(ShowWindow);
        reconnectPopup.Closed += (_, _) => reconnectPopup = null;
    }

    private async void OnBluetoothConnected(PairedDevice device)
    {
        if (!viewModel.Connected) viewModel.Refresh();
        if (!reconnectHistory.IsReturning(device.Raw))
        {
            Save(preferences with { ReconnectHistory = reconnectHistory.Snapshot() });
            return;
        }

        try
        {
            PrepareReconnectPopup();
            var connection = new EarbudConnection(device.Raw, EarbudProfiles.ByName(device.Name)?.Name ?? device.Name);
            reconnectPopup?.ShowConnection(connection, Root.RequestedTheme);
            if (viewModel.CurrentBattery(device.Raw) is { } currentReading)
                reconnectPopup?.UpdateBattery(currentReading);
            if (await Task.Run(() => WindowsBattery.Read(device)) is int level)
                reconnectPopup?.UpdateBattery(connection with { HeadsetLevel = level });
        }
        catch (Exception error) when (error is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            System.Diagnostics.Debug.WriteLine(error);
        }
    }

    private void ExitFromTray()
    {
        exiting = true;
        Close();
    }

    private void Navigate(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem { Tag: string tag }) return;
        Overview.Visibility = tag == "overview" ? Visibility.Visible : Visibility.Collapsed;
        Sound.Visibility = tag == "sound" ? Visibility.Visible : Visibility.Collapsed;
        Touch.Visibility = tag == "touch" ? Visibility.Visible : Visibility.Collapsed;
        if (tag == "devices" && Catalog.Content is null) Catalog.Content = new DeviceCatalogPage();
        Catalog.Visibility = tag == "devices" ? Visibility.Visible : Visibility.Collapsed;
        Settings.Visibility = tag == "settings" ? Visibility.Visible : Visibility.Collapsed;
        FeedbackBar.Visibility = tag is "sound" or "touch" ? Visibility.Visible : Visibility.Collapsed;
        PageScroll.ChangeView(null, 0, null, true);
    }

    private void RefreshClicked(object sender, RoutedEventArgs args) => viewModel.Refresh();

    private void BrowseDevices(object sender, RoutedEventArgs args) => Navigation.SelectedItem = DevicesItem;

    private async void BluetoothSettingsClicked(object sender, RoutedEventArgs args) =>
        await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:bluetooth"));

    private async void ApplySound(object sender, RoutedEventArgs args) => await viewModel.ApplySoundAsync();
    private async void ApplyGestures(object sender, RoutedEventArgs args) => await viewModel.ApplyGesturesAsync();

    private void SetTheme(string theme) => Root.RequestedTheme = theme switch
    {
        "Light" => ElementTheme.Light,
        "Dark" => ElementTheme.Dark,
        _ => ElementTheme.Default
    };

    private void UpdateCaptionButtons()
    {
        if (new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast) return;
        bool light = Root.ActualTheme == ElementTheme.Light;
        var titleBar = AppWindow.TitleBar;
        titleBar.ButtonForegroundColor = light ? Colors.Black : Colors.White;
        titleBar.ButtonInactiveForegroundColor = light ? Colors.DimGray : Colors.LightGray;
        titleBar.ButtonHoverForegroundColor = titleBar.ButtonForegroundColor;
        titleBar.ButtonPressedForegroundColor = titleBar.ButtonForegroundColor;
    }

    private void ThemeChanged(object sender, SelectionChangedEventArgs args)
    {
        if (!settingsReady || ThemePicker.SelectedItem is not string theme) return;
        SetTheme(theme);
        Save(preferences with { Theme = theme });
    }

    private void AlertsChanged(object sender, RoutedEventArgs args)
    {
        if (!settingsReady) return;
        viewModel.AlertsEnabled = AlertsToggle.IsOn;
        Save(preferences with { BatteryAlerts = AlertsToggle.IsOn });
    }

    private void Save(Preferences value)
    {
        try
        {
            DesktopSettings.Save(value);
            preferences = value;
            SettingsError.Text = "";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            SettingsError.Text = $"Could not save preferences. {error.Message}";
        }
    }

    private async Task InitializeStartupAsync()
    {
        try
        {
            StartupToggle.IsOn = await DesktopSettings.StartsWithWindowsAsync();
            StartupToggle.IsEnabled = true;
        }
        catch (Exception error)
        {
            SettingsError.Text = $"Could not read startup settings. {error.Message}";
        }
        finally
        {
            updatingStartup = false;
        }
    }

    private async void StartupChanged(object sender, RoutedEventArgs args)
    {
        if (updatingStartup || !settingsReady) return;
        updatingStartup = true;
        bool enabled = StartupToggle.IsOn;
        StartupToggle.IsEnabled = false;
        try
        {
            await DesktopSettings.SetStartupAsync(enabled);
            SettingsError.Text = "";
        }
        catch (Exception error)
        {
            SettingsError.Text = $"Could not change startup. {error.Message}";
            StartupToggle.IsOn = !enabled;
        }
        finally
        {
            StartupToggle.IsEnabled = true;
            updatingStartup = false;
        }
    }
}
