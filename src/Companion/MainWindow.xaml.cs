using System;
using System.Drawing;
using System.IO;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Forms = System.Windows.Forms;

namespace BudsCompanion;

public sealed partial class MainWindow : Window
{
    private readonly DeviceViewModel viewModel;
    private readonly Forms.NotifyIcon tray;
    private readonly Forms.ContextMenuStrip trayMenu;
    private readonly Icon? customIcon;
    private Preferences preferences;
    private bool settingsReady;
    private bool exiting;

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
        ThemePicker.SelectedIndex = preferences.Theme switch { "Light" => 1, "Dark" => 2, _ => 0 };
        SetTheme(preferences.Theme);
        UpdateCaptionButtons();
        AlertsToggle.IsOn = viewModel.AlertsEnabled = preferences.BatteryAlerts;
        try { StartupToggle.IsOn = DesktopSettings.StartsWithWindows(); }
        catch (Exception error) { SettingsError.Text = error.Message; }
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
            viewModel.Dispose();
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
        _ = viewModel.RunAsync();
    }

    public void ShowWindow()
    {
        AppWindow.Show();
        Activate();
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
        Settings.Visibility = tag == "settings" ? Visibility.Visible : Visibility.Collapsed;
        FeedbackBar.Visibility = tag is "sound" or "touch" ? Visibility.Visible : Visibility.Collapsed;
        PageScroll.ChangeView(null, 0, null, true);
    }

    private void RefreshClicked(object sender, RoutedEventArgs args) => viewModel.Refresh();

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

    private void StartupChanged(object sender, RoutedEventArgs args)
    {
        if (!settingsReady) return;
        try
        {
            DesktopSettings.SetStartup(StartupToggle.IsOn);
            SettingsError.Text = "";
        }
        catch (Exception error)
        {
            SettingsError.Text = $"Could not change startup. {error.Message}";
            settingsReady = false;
            StartupToggle.IsOn = !StartupToggle.IsOn;
            settingsReady = true;
        }
    }
}


