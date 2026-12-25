using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace QuickClock;

// A single 280 x 120 drawing is shared by the live overlay and its thumbnail.
// WPF retains the drawing until the minute or a preference changes.
public sealed partial class StyledFace : FrameworkElement
{
    private ClockSettings settings = new();
    private DateTime now;
    private string time = "";
    private string period = "";
    private DrawingContext dc = null!;

    public StyledFace()
    {
        Width = 280;
        Height = 120;
        IsHitTestVisible = false;
    }

    public void Update(ClockSettings value, DateTime date)
    {
        date = date.AddTicks(-(date.Ticks % TimeSpan.TicksPerMinute));
        if (date == now && settings == value) return;
        now = date;
        settings = value;
        time = date.ToString(value.TwelveHour ? "hh:mm" : "HH:mm", CultureInfo.InvariantCulture);
        period = value.TwelveHour ? (date.Hour < 12 ? " AM" : " PM") : "";
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext context)
    {
        if (time.Length == 0) return;
        dc = context;
        switch (settings.Theme)
        {
            case "Lock Screen": LockScreen(); break;
            case "Flip": Flip(); break;
            case "Bauhaus": Bauhaus(); break;
            case "Retro LCD": Lcd(); break;
            case "Sakura": Sakura(); break;
            case "Synthwave": Synthwave(); break;
            case "Midnight": Midnight(); break;
            case "Boarding Pass": Ticket(); break;
            default: Original(); break;
        }
        dc = null!;
    }

    private static Color ColorOf(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    private static Brush Paint(string hex) => new SolidColorBrush(ColorOf(hex));
    private static Brush Fade(string a, string b) => new LinearGradientBrush(ColorOf(a), ColorOf(b), 90);
    private void Box(double x, double y, double w, double h, double r, string color) =>
        dc.DrawRoundedRectangle(Paint(color), null, new Rect(x,y,w,h), r,r);
    private void Circle(double x, double y, double r, string color) =>
        dc.DrawEllipse(Paint(color), null, new Point(x,y),r,r);
    private void Line(double x, double y, double x2, double y2, string color, double width = 1) =>
        dc.DrawLine(new Pen(Paint(color),width),new Point(x,y),new Point(x2,y2));

    // Work with the actual ink bounds, so typefaces with different ascenders stay centered.
    private Geometry Lettering(string text, string family, bool bold, bool italic)
    {
        var face = new Typeface(new FontFamily(family), italic ? FontStyles.Italic : FontStyles.Normal,
            bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
        return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            face, 100, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip).BuildGeometry(new Point());
    }

    private void Fit(Geometry ink, Rect area, Brush fill, string? outline = null, double stroke = 1, Rect? frame = null)
    {
        Rect b = frame ?? ink.Bounds;
        if (b.IsEmpty || b.Width <= 0 || b.Height <= 0) return;
        double scale = Math.Min(area.Width / b.Width, area.Height / b.Height);
        double x = area.X + (area.Width - scale*b.Width)/2 - scale*b.X;
        double y = area.Y + (area.Height - scale*b.Height)/2 - scale*b.Y;
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,x,y));
        dc.DrawGeometry(fill, outline == null ? null : new Pen(Paint(outline),stroke/scale),ink);
        dc.Pop();
    }

    private void Label(string text, double cx, double cy, double width, double height, string color,
        string font = "Segoe UI", bool bold = false, string? outline = null)
    {
        height *= settings.DateSize / 16.0;
        Fit(Lettering(text,font,bold,false),new Rect(cx-width/2,cy-height/2,width,height),Paint(color),outline);
    }

    private void Digits(string text, double cx, double cy, double width, double height, Brush fill,
        bool bold = false, bool italic = false, string? outline = null, double stroke = 1)
    {
        Geometry ink = settings.Font switch
        {
            "Dot Matrix" => Digital(text, true),
            "Seven Segment" => Digital(text, false),
            _ => Lettering(text, settings.Font, bold, italic)
        };
        double size = settings.TimeSize / 84.0;
        if (settings.Theme == "Flip" && settings.Font != "Dot Matrix" && settings.Font != "Seven Segment")
        {
            // Use one scale for all tiles, including a narrow 1.
            Rect reference = Lettering("8", settings.Font, bold, italic).Bounds;
            if (!reference.IsEmpty && reference.Width > 0)
                height = Math.Min(height, width * reference.Height / reference.Width);
        }
        // A narrow leading 1 must occupy the same LCD cell as a lit 8.
        Rect? frame = settings.Font == "Seven Segment"
            ? new Rect(0, 0, text.Length == 1 ? 43 : 220, 70) : null;
        Fit(ink,new Rect(cx-width*size/2, cy-height*size/2,width*size,height*size),fill,outline,stroke,frame);
    }

    private static Geometry Digital(string text, bool dots)
    {
        // Segments run clockwise from the top, followed by the middle bar.
        int[] masks = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };
        var result = new GeometryGroup();
        double x = 0;
        foreach (char c in text)
        {
            if (c == ':')
            {
                foreach (int y in new[] { 22, 48 })
                    result.Children.Add(new EllipseGeometry(new Point(x+4,y),4,4));
                x += 18;
                continue;
            }
            if (dots)
            {
                int i = 0;
                foreach (char bit in DotClock.Digits[c-'0'])
                {
                    if (bit == '/') continue;
                    if (bit == '1') result.Children.Add(new EllipseGeometry(new Point(x+i%5*10,i/5*10+5),3.5,3.5));
                    i++;
                }
                x += 58;
                continue;
            }
            for (int i=0;i<7;i++)
            {
                if ((masks[c-'0'] & (1<<i)) == 0) continue;
                bool horizontal = i is 0 or 3 or 6;
                double left = x + (horizontal ? 5 : i is 1 or 2 ? 36 : 0);
                double top = horizontal ? (i == 0 ? 0 : i == 3 ? 64 : 32) : (i is 1 or 5 ? 5 : 37);
                result.Children.Add(new RectangleGeometry(new Rect(left,top,horizontal ? 33 : 7,horizontal ? 6 : 28),2,2));
            }
            x += 53;
        }
        return result;
    }
}
