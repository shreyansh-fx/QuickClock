using System.Windows;

namespace QuickClock;

public partial class App : Application
{
    private void StartClock(object sender, StartupEventArgs e)
    {
        // StartupUri would automatically show the overlay.
        bool preview = System.Array.Exists(e.Args, arg => arg == "--preview");
        var clock = new MainWindow(preview);
        MainWindow = clock;
        if (preview) clock.OpenSettings();
    }
}
