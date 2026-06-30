using System.Windows;
using NLog;

namespace PdfOcrApp.Gui;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        LogManager.LoadConfiguration("NLog.config");
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        LogManager.Shutdown();
        base.OnExit(e);
    }
}
