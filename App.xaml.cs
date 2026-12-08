using System.Windows;
using PhantomX.Services;

namespace PhantomX;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Settings must exist before the main window is created by StartupUri.
        SettingsService.Load();
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Write("Unhandled: " + args.Exception);
            MessageBox.Show(args.Exception.Message, "PhantomX error");
            args.Handled = true;
        };
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SettingsService.Save();
        base.OnExit(e);
    }
}
