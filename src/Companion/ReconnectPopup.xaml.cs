using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using RedmiBudsSettings.Protocol;
using Windows.Graphics;
using Windows.UI.ViewManagement;

namespace BudsCompanion;

public sealed partial class ReconnectPopup : Window
{
    private readonly Action openApp;
    private readonly DispatcherQueueTimer autoHide;
    private readonly nint hwnd;
    private Storyboard? entrance;
    private ulong? visibleAddress;
    private bool hasComponentBattery;

    internal ReconnectPopup(Action openApp)
    {
        InitializeComponent();
        Title = "Buds Companion connection";
        this.openApp = openApp;

        var presenter = OverlappedPresenter.Create();
        presenter.SetBorderAndTitleBar(false, false);
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.IsAlwaysOnTop = true;
        AppWindow.SetPresenter(presenter);
        AppWindow.IsShownInSwitchers = false;

        hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        const int extendedStyle = -20;
        const int noActivate = 0x08000000;
        SetWindowLongPtr(hwnd, extendedStyle, GetWindowLongPtr(hwnd, extendedStyle) | noActivate);
        int rounded = 2;
        DwmSetWindowAttribute(hwnd, 33, ref rounded, sizeof(int));

        autoHide = DispatcherQueue.CreateTimer();
        autoHide.Interval = TimeSpan.FromSeconds(6);
        autoHide.IsRepeating = false;
        autoHide.Tick += (_, _) => HideCard();
        Closed += (_, _) => autoHide.Stop();
    }

    internal void ShowConnection(EarbudConnection connection, ElementTheme theme)
    {
        Root.RequestedTheme = theme;
        DeviceTitle.Text = connection.Name;
        visibleAddress = connection.Address;
        hasComponentBattery = false;
        BatteryStatus.Visibility = Visibility.Visible;
        BatteryTiles.ColumnDefinitions.Clear();
        BatteryTiles.Children.Clear();

        nint foreground = GetForegroundWindow();
        var monitor = foreground == 0 ? DisplayArea.Primary :
            DisplayArea.GetFromWindowId(Microsoft.UI.Win32Interop.GetWindowIdFromWindow(foreground),
                DisplayAreaFallback.Primary);
        var workArea = monitor.WorkArea;
        double scale = Math.Max(96u, GetDpiForWindow(foreground)) / 96.0;
        int width = Math.Min(workArea.Width, (int)Math.Round(396 * scale));
        int height = Math.Min(workArea.Height, (int)Math.Round(372 * scale));
        AppWindow.MoveAndResize(new RectInt32(
            workArea.X + (workArea.Width - width) / 2,
            workArea.Y + (workArea.Height - height) / 2, width, height));
        int diameter = (int)Math.Round(56 * scale);
        nint region = CreateRoundRectRgn(0, 0, width + 1, height + 1, diameter, diameter);
        if (region != 0 && SetWindowRgn(hwnd, region, true) == 0) DeleteObject(region);

        entrance?.Stop();
        bool animate = new UISettings().AnimationsEnabled;
        Card.Opacity = animate ? 0 : 1;
        Slide.Y = animate ? 12 : 0;
        AppWindow.Show(false);
        Artwork.Play(connection.Name, animate);
        if (animate)
        {
            entrance = new Storyboard();
            AddAnimation(Card, "Opacity", 0, 1);
            AddAnimation(Slide, "Y", 12, 0);
            entrance.Begin();
        }

        autoHide.Stop();
        autoHide.Start();
    }

    internal void UpdateBattery(EarbudConnection reading)
    {
        if (visibleAddress != reading.Address) return;
        bool details = reading.Left is not null || reading.Right is not null || reading.Case is not null;
        if (!details && (hasComponentBattery || reading.HeadsetLevel is null)) return;

        BatteryStatus.Visibility = Visibility.Collapsed;
        BatteryTiles.ColumnDefinitions.Clear();
        BatteryTiles.Children.Clear();
        hasComponentBattery = details;
        if (reading.HeadsetLevel is int level)
            AddBattery("Headset", new Battery(level, false));
        else
        {
            AddBattery("Left", reading.Left);
            AddBattery("Right", reading.Right);
            AddBattery("Case", reading.Case);
        }
    }

    private void AddAnimation(DependencyObject element, string property, double from, double to)
    {
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = new Duration(TimeSpan.FromMilliseconds(260)),
            EnableDependentAnimation = true,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(animation, element);
        Storyboard.SetTargetProperty(animation, property);
        entrance!.Children.Add(animation);
    }

    private void AddBattery(string label, Battery? reading)
    {
        int column = BatteryTiles.ColumnDefinitions.Count;
        BatteryTiles.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var content = new StackPanel { Spacing = 2, HorizontalAlignment = HorizontalAlignment.Center };
        content.Children.Add(new TextBlock
        {
            Text = reading is null ? "—" : reading.Charging ? $"{reading.Level}% ⚡" : $"{reading.Level}%",
            FontSize = 22,
            TextAlignment = TextAlignment.Center
        });
        content.Children.Add(new TextBlock { Text = label, FontSize = 12, TextAlignment = TextAlignment.Center });
        var description = reading is null ? $"{label} battery unavailable" :
            $"{label} battery {reading.Level} percent{(reading.Charging ? ", charging" : "")}";
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(content, description);
        Grid.SetColumn(content, column);
        BatteryTiles.Children.Add(content);
    }

    private void HideCard()
    {
        autoHide.Stop();
        visibleAddress = null;
        Artwork.Stop();
        AppWindow.Hide();
    }

    private void Dismiss(object sender, RoutedEventArgs args) => HideCard();

    private void OpenApp(object sender, RoutedEventArgs args)
    {
        HideCard();
        openApp();
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetWindowLongPtr(nint hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern nint SetWindowLongPtr(nint hwnd, int index, nint value);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint hwnd);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);

    [DllImport("gdi32.dll")]
    private static extern nint CreateRoundRectRgn(int left, int top, int right, int bottom, int width, int height);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(nint hwnd, nint region, [MarshalAs(UnmanagedType.Bool)] bool redraw);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(nint handle);
}
