using System.Windows;

namespace QuickClock;

public partial class App : Application
{
    private void StartClock(object sender, StartupEventArgs e)
    {
        // StartupUri would automatically show the overlay.
        MainWindow = new MainWindow();
    }
}
