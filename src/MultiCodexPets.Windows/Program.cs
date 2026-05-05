using System.Windows;

namespace MultiCodexPets.Windows;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, "MultiCodexPets.Windows", out var createdNew);
        if (!createdNew)
        {
            System.Windows.MessageBox.Show("Multi Codex Pets is already running.", "Multi Codex Pets", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var app = new App();
        app.Run();
    }
}
