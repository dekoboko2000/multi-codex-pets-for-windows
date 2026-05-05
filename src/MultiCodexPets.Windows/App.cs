using System.Windows;
using System.Windows.Media;

namespace MultiCodexPets.Windows;

public sealed class App : System.Windows.Application
{
    private TrayController? _trayController;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _trayController = new TrayController();
        _trayController.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayController?.Dispose();
        base.OnExit(e);
    }
}
