using System.Windows;
using System.Threading;

namespace PadControl;

public partial class App : Application
{
    private Mutex? instance;

    protected override void OnStartup(StartupEventArgs e)
    {
        instance = new Mutex(false, @"Local\Better-controller", out bool firstInstance);
        if (!firstInstance)
        {
            Shutdown();
            return;
        }

        base.OnStartup(e);
        var window = new MainWindow();
        MainWindow = window;
        if (e.Args.Contains(WindowsStartup.Argument, StringComparer.OrdinalIgnoreCase))
            window.WindowState = WindowState.Minimized;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        instance?.Dispose();
        base.OnExit(e);
    }
}
