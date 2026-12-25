using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace QuickClock;

public partial class MainWindow
{
    private bool moving;
    private bool dragging;
    private Vector grabOffset;


    // Screen bounds and cursor coordinates share the same virtual desktop origin.
    // Convert both to WPF units, including negative coordinates left of the primary.
    private static double UnitsPerPixel =>
        SystemParameters.PrimaryScreenWidth / Forms.Screen.PrimaryScreen!.Bounds.Width;

    private static Point Pointer()
    {
        var p = Forms.Cursor.Position;
        double unit = UnitsPerPixel;
        return new Point(p.X * unit, p.Y * unit);
    }

    private static Rect Bounds(Forms.Screen screen)
    {
        var b = screen.Bounds;
        double unit = UnitsPerPixel;
        return new Rect(b.X * unit, b.Y * unit, b.Width * unit, b.Height * unit);
    }

    private void PlaceClock()
    {
        var screen = Array.Find(Forms.Screen.AllScreens, s => s.DeviceName == settings.Display)
            ?? Forms.Screen.PrimaryScreen!;
        var bounds = Bounds(screen);
        double scale = settings.Size / 100.0;
        Left = bounds.X + Offset(bounds.Width - 280 * scale, settings.Position % 3, settings.CustomX) - 12 * scale;
        Top = bounds.Y + Offset(bounds.Height - 120 * scale, settings.Position / 3, settings.CustomY) - 20 * scale;
    }

    private static double Offset(double space, int anchor, double? custom)
    {
        if (space <= 0) return 0;
        if (custom.HasValue) return space * custom.Value;
        double inset = Math.Min(20, space / 2);
        return inset + (space - 2 * inset) * anchor / 2;
    }

    private void DisplaysChanged(object? sender, EventArgs e)
    {
        Dispatcher.InvokeAsync(() =>
        {
            if (exiting) return;
            SetMoveMode(false);
            if (editor != null) editor.SyncPosition(settings);
            else if (requestedVisible) PlaceClock();
        });
    }

    private void SetMoveMode(bool enabled)
    {
        if (moving == enabled) return;
        if (enabled && !requestedVisible) ToggleClock();
        moving = enabled;
        dragging = false;
        if (Glass.IsMouseCaptured) Glass.ReleaseMouseCapture();

        // Keep NOACTIVATE even while dragging so the editor retains keyboard focus.
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            int style = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, enabled
                ? style & ~WS_EX_TRANSPARENT : style | WS_EX_TRANSPARENT);
        }

        Glass.BorderBrush = enabled ? Brushes.IndianRed : useArtwork ? Brushes.Transparent : originalRim;
        Glass.Background = enabled && useArtwork ? new SolidColorBrush(Color.FromArgb(12, 255, 255, 255))
            : useArtwork ? Brushes.Transparent : originalGlass;
        Glass.Cursor = enabled ? Cursors.SizeAll : null;
        editor?.ShowMoveState(enabled);
        if (!enabled && !exiting) PlaceClock();
    }

    private void StartDrag(object sender, MouseButtonEventArgs e)
    {
        if (!moving) return;
        grabOffset = Pointer() - new Point(Left, Top);
        dragging = Glass.CaptureMouse();
        if (!dragging) SetMoveMode(false);
        e.Handled = true;
    }

    private void DragClock(object sender, MouseEventArgs e)
    {
        if (!dragging) return;
        var origin = Pointer() - grabOffset;
        Left = origin.X;
        Top = origin.Y;
    }

    private void EndDrag(object sender, MouseButtonEventArgs e)
    {
        if (!dragging) return;
        DragClock(sender, e);
        var screen = Forms.Screen.FromPoint(Forms.Cursor.Position);
        var b = Bounds(screen);
        double scale = settings.Size / 100.0;
        settings = settings with
        {
            Display = screen.DeviceName,
            CustomX = Math.Clamp((Left + 12 * scale - b.X) / Math.Max(1, b.Width - 280 * scale), 0, 1),
            CustomY = Math.Clamp((Top + 20 * scale - b.Y) / Math.Max(1, b.Height - 120 * scale), 0, 1)
        };
        SetMoveMode(false);
        editor?.SyncPosition(settings);
        e.Handled = true;
    }
}
