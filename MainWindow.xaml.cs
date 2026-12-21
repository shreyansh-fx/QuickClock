using System;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Runtime.InteropServices;
using System.Drawing;
using Forms = System.Windows.Forms;

namespace QuickClock;

public partial class MainWindow : Window
{
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(
        IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(
        IntPtr hWnd, int nIndex, int dwNewLong);

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WS_EX_APPWINDOW = 0x00040000;

    private readonly DispatcherTimer timer = new();
    private readonly Forms.NotifyIcon trayIcon;
    private readonly GlobalHotkey? hotkey;

    private const int WS_EX_TRANSPARENT = 0x20;
    private readonly DotClock clock;
    private bool requestedVisible;

    private DateTime displayedDate;

    public MainWindow()
    {
        InitializeComponent();
        clock = new DotClock(ClockDots);
        SetFrame(0);
        timer.Interval = TimeSpan.FromSeconds(1);
        timer.Tick += (sender, e) => UpdateClock();

        // System tray
        trayIcon = new Forms.NotifyIcon
        {
            Icon = LoadTrayIcon(),

            Text = "QuickClock",
            Visible = true
        };

        trayIcon.ContextMenuStrip =
            new Forms.ContextMenuStrip();

        trayIcon.ContextMenuStrip.Items.Add(
            "Toggle Clock", null,
            (sender, e) => ToggleClock()
        );

        trayIcon.ContextMenuStrip.Items.Add(
            "Exit", null,
            (sender, e) => Close()
        );

        trayIcon.DoubleClick +=
            (sender, e) => ToggleClock();

        // Global shortcut
        try
        {
            hotkey = new GlobalHotkey();

            hotkey.Triggered += () =>
            {
                Dispatcher.BeginInvoke(
                    new Action(ToggleClock)
                );
            };
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(ex.Message);
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconExW(string path, int index,
        IntPtr largeIcons, out IntPtr smallIcon, uint count);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);

    private static Icon LoadTrayIcon()
    {
        // Ask the shell for the small frame directly to avoid scaling a large icon twice.
        if (ExtractIconExW(Environment.ProcessPath!, 0, IntPtr.Zero, out var handle, 1) != 1 ||
            handle == IntPtr.Zero)
            return (Icon)SystemIcons.Application.Clone();

        try
        {
            using var icon = System.Drawing.Icon.FromHandle(handle);
            return (Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    private void CenterClock()
    {
        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2;

        Top = 0;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        IntPtr hwnd =
            new WindowInteropHelper(this).Handle;

        int style = GetWindowLong(hwnd, GWL_EXSTYLE);

        style |= WS_EX_TOOLWINDOW | WS_EX_TRANSPARENT;
        style |= WS_EX_NOACTIVATE;
        style &= ~WS_EX_APPWINDOW;

        SetWindowLong(hwnd, GWL_EXSTYLE, style);
    }

    private void UpdateClock()
    {
        DateTime now = DateTime.Now;

        clock.Render(
            now.ToString(
                "HH:mm",
                System.Globalization.CultureInfo.InvariantCulture
            )
        );

        if (displayedDate != now.Date)
        {
            displayedDate = now.Date;
            DateText.Text = now.ToString("ddd, dd MMM").ToUpper();
        }
    }

    // A single animated value lets a reversal pick up from the current frame.
    private static readonly DependencyProperty ProgressProperty =
        DependencyProperty.Register("Progress", typeof(double), typeof(MainWindow),
            new PropertyMetadata(0d, (owner, args) =>
                ((MainWindow)owner).SetFrame((double)args.NewValue)));

    private void SetFrame(double progress)
    {
        double p = Math.Clamp(progress, 0, 1);
        double stretch = progress * progress;
        Expansion.ScaleX = 0.086 + 0.914 * stretch;
        Expansion.ScaleY = 0.20 + 0.80 * progress;
        Slide.Y = -80 * (1 - p) * (1 - p);
        Glass.CornerRadius = new CornerRadius(22 + 38 * (1 - p));
        Glass.Opacity = Math.Min(1, p * 4);
        ClockContent.Opacity = Math.Clamp((p - 0.74) / 0.26, 0, 1);
    }

    private void ToggleClock()
    {
        requestedVisible = !requestedVisible;
        if (requestedVisible)
        {
            CenterClock();
            UpdateClock();
            Show();
            timer.Start();
        }

        double current = (double)GetValue(ProgressProperty);
        var motion = new DoubleAnimationUsingKeyFrames();
        motion.KeyFrames.Add(new LinearDoubleKeyFrame(current, TimeSpan.Zero));
        if (requestedVisible)
        {
            motion.KeyFrames.Add(new SplineDoubleKeyFrame(1.018,
                TimeSpan.FromMilliseconds(320), new KeySpline(0.24, 0.52, 0.30, 1)));
            motion.KeyFrames.Add(new SplineDoubleKeyFrame(1,
                TimeSpan.FromMilliseconds(450), new KeySpline(0.3, 0, 0.4, 1)));
        }
        else
        {
            motion.KeyFrames.Add(new SplineDoubleKeyFrame(0,
                TimeSpan.FromMilliseconds(270), new KeySpline(0.42, 0, 0.66, 1)));
            motion.Completed += (_, _) =>
            {
                if (requestedVisible) return;
                timer.Stop();
                Hide();
            };
        }
        BeginAnimation(ProgressProperty, motion);
    }
    protected override void OnClosed(EventArgs e)
    {
        timer.Stop();

        hotkey?.Dispose();

        trayIcon.Visible = false;
        trayIcon.ContextMenuStrip?.Dispose();
        trayIcon.Icon?.Dispose();
        trayIcon.Dispose();

        base.OnClosed(e);
    }
}




