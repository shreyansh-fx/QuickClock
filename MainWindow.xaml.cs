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
    private readonly Forms.NotifyIcon? trayIcon;
    private readonly GlobalHotkey? hotkey;

    private const int WS_EX_TRANSPARENT = 0x20;
    private readonly DotClock clock;
    private readonly System.Windows.Media.Brush originalGlass;
    private readonly System.Windows.Media.Brush originalRim;
    private bool useArtwork;
    private bool requestedVisible;
    private bool exiting;

    private DateTime displayedDate;

    private readonly bool preview;
    private ClockSettings settings;
    private SettingsWindow? editor;

    public MainWindow(bool preview = false)
    {
        InitializeComponent();
        originalGlass = Glass.Background;
        originalRim = Glass.BorderBrush;
        this.preview = preview;
        settings = preview ? new() : ClockSettings.Load();
        clock = new DotClock(ClockDots);
        SetFrame(0);
        Glass.MouseLeftButtonDown += StartDrag;
        Glass.MouseMove += DragClock;
        Glass.MouseLeftButtonUp += EndDrag;
        Glass.LostMouseCapture += (_, _) => { if (dragging) SetMoveMode(false); };
        timer.Interval = TimeSpan.FromSeconds(1);
        timer.Tick += (sender, e) => UpdateClock();

        if (preview) return;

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
            "Settings", null, (_, _) => OpenSettings());
        trayIcon.ContextMenuStrip.Items.Add(new Forms.ToolStripSeparator());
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

    internal void OpenSettings()
    {
        if (editor != null)
        {
            editor.Activate();
            return;
        }

        bool restoreHidden = !requestedVisible;
        if (restoreHidden) ToggleClock();
        editor = new SettingsWindow(settings, preview);
        editor.MoveRequested += SetMoveMode;
        editor.ReplayRequested += ReplayClock;
        editor.Changed += value =>
        {
            SetMoveMode(false);
            settings = value;
            if (!requestedVisible) ToggleClock();
            else ApplySettings();
        };
        editor.Closed += (_, _) =>
        {
            SetMoveMode(false);
            editor = null;
            if (preview)
            {
                if (!exiting) Close();
                return;
            }
            if (!exiting && restoreHidden && requestedVisible) ToggleClock();
            try { settings.Save(); }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
            {
                MessageBox.Show("Could not save settings. " + ex.Message, "QuickClock");
            }
        };
        editor.Show();
    }

    private void ApplySettings()
    {
        double scale = settings.Size / 100.0;
        Width = 304 * scale;
        Height = 152 * scale;
        PlaceClock();

        bool dots = settings.Font == "Dot Matrix";
        ApplyStyle();
        DotFace.Visibility = dots ? Visibility.Visible : Visibility.Collapsed;
        TextFace.Visibility = dots ? Visibility.Collapsed : Visibility.Visible;
        if (!dots && TimeText.FontFamily.Source != settings.Font)
            TimeText.FontFamily = new System.Windows.Media.FontFamily(settings.Font);
        UpdateClock();
    }
    private void ApplyStyle()
    {
        useArtwork = ClockStyle.Find(settings.Theme) != ClockStyle.All[0] || settings.Font == "Seven Segment";
        Glass.Background = useArtwork ? System.Windows.Media.Brushes.Transparent : originalGlass;
        Glass.BorderBrush = useArtwork ? System.Windows.Media.Brushes.Transparent : originalRim;
        ClockContent.Visibility = useArtwork ? Visibility.Collapsed : Visibility.Visible;
        Artwork.Visibility = useArtwork ? Visibility.Visible : Visibility.Collapsed;
        SetFrame((double)GetValue(ProgressProperty));
        DateText.FontSize = settings.DateSize;
        // Keep a margin around the face even with a tall date and large digits.
        double height = settings.TimeSize;
        TextFace.Height = DotFace.Height = height;
        DotFace.Width = Math.Min(244, 240 * height / 70);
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
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += DisplaysChanged;
    }

    private void UpdateClock()
    {
        DateTime now = DateTime.Now;

        if (useArtwork)
        {
            Artwork.Update(settings, now);
            return;
        }
        string time = now.ToString(settings.TwelveHour ? "hh:mm" : "HH:mm",
            System.Globalization.CultureInfo.InvariantCulture);
        if (settings.Font == "Dot Matrix") clock.Render(time);
        else TimeText.Text = time;
        Period.Text = settings.TwelveHour ? (now.Hour < 12 ? "AM" : "PM") : "";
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
        // Only the centered edge presets have a natural screen edge to emerge from.
        double origin = settings.CustomX.HasValue ? 0 : settings.Position switch
        {
            1 => -80,
            7 => 72,
            _ => 0
        };
        Slide.Y = origin * (1 - p) * (1 - p);
        double radius = 22;
        Glass.CornerRadius = new CornerRadius(radius + (60 - radius) * (1 - p));
        Glass.Opacity = Math.Min(1, p * 4);
        if (useArtwork)
        {
            // Preserve lettering and circular dials during the reveal.
            Expansion.ScaleX = Expansion.ScaleY = 0.78 + 0.22 * progress;
            Glass.Opacity = p;
            Slide.Y *= 0.18;
        }
        ClockContent.Opacity = Math.Clamp((p - 0.74) / 0.26, 0, 1);
    }

    private void ToggleClock()
    {
        SetMoveMode(false);
        requestedVisible = !requestedVisible;
        if (requestedVisible)
        {
            ApplySettings();
            Show();
            timer.Start();
        }

        AnimateClock(replay: false);
    }

    private void ReplayClock()
    {
        if (!requestedVisible)
        {
            ToggleClock();
            return;
        }
        SetMoveMode(false);
        AnimateClock(replay: true);
    }

    private void AnimateClock(bool replay)
    {
        // Replay uses the same frames without hiding the window between phases.
        double current = (double)GetValue(ProgressProperty);
        var motion = new DoubleAnimationUsingKeyFrames();
        motion.KeyFrames.Add(new LinearDoubleKeyFrame(current, TimeSpan.Zero));
        if (!requestedVisible || replay)
        {
            motion.KeyFrames.Add(new SplineDoubleKeyFrame(0,
                TimeSpan.FromMilliseconds(270), new KeySpline(0.42, 0, 0.66, 1)));
        }
        if (requestedVisible)
        {
            int start = replay ? 270 : 0;
            motion.KeyFrames.Add(new SplineDoubleKeyFrame(1.018,
                TimeSpan.FromMilliseconds(start + 320), new KeySpline(0.24, 0.52, 0.30, 1)));
            motion.KeyFrames.Add(new SplineDoubleKeyFrame(1,
                TimeSpan.FromMilliseconds(start + 450), new KeySpline(0.3, 0, 0.4, 1)));
        }
        else
        {
            motion.Completed += (_, _) =>
            {
                if (requestedVisible || exiting) return;
                timer.Stop();
                Hide();
            };
        }
        BeginAnimation(ProgressProperty, motion);
    }
    protected override void OnClosed(EventArgs e)
    {
        timer.Stop();

        exiting = true;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= DisplaysChanged;
        hotkey?.Dispose();

        editor?.Close();
        if (trayIcon != null)
        {
            trayIcon.Visible = false;
            trayIcon.ContextMenuStrip?.Dispose();
            trayIcon.Icon?.Dispose();
            trayIcon.Dispose();
        }

        base.OnClosed(e);
    }
}
