using System;
using System.Linq;
using System.Threading;
using Microsoft.UI.Xaml;
#if BUDS_MSIX
using Microsoft.Windows.AppLifecycle;
#endif

namespace BudsCompanion;

public partial class App : Application
{
    private Mutex? instance;
    private EventWaitHandle? showWindow;
    private RegisteredWaitHandle? showRegistration;
    private MainWindow? window;

    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        showWindow = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\RedmiBudsCompanion.Show");
        instance = new Mutex(true, @"Local\RedmiBudsCompanion.Instance", out bool primary);
        if (!primary)
        {
            showWindow.Set();
            Exit();
            return;
        }

        bool background = Environment.GetCommandLineArgs().Contains("--background");
#if BUDS_MSIX
        background |= AppInstance.GetCurrent().GetActivatedEventArgs().Kind == ExtendedActivationKind.StartupTask;
#endif
        window = new MainWindow();
        showRegistration = ThreadPool.RegisterWaitForSingleObject(showWindow, (_, _) =>
            window.DispatcherQueue.TryEnqueue(window.ShowWindow), null, Timeout.Infinite, false);
        window.Closed += (_, _) =>
        {
            showRegistration.Unregister(null);
            showWindow.Dispose();
            instance.Dispose();
        };
        window.Start(background);
    }
}

