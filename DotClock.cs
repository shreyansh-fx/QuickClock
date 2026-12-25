using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;

namespace QuickClock;

public sealed class DotClock
{
    private static readonly string[] Digits =
    {
        "01110/11011/11011/11011/11011/11011/01110",
        "00100/01100/00100/00100/00100/00100/01110",
        "01110/11011/00011/00110/01100/11000/11111",
        "11110/00011/00011/01110/00011/00011/11110",
        "11011/11011/11011/11111/00011/00011/00011",
        "11111/11000/11000/11110/00011/00011/11110",
        "01110/11000/11000/11110/11011/11011/01110",
        "11111/00011/00011/00110/00110/01100/01100",
        "01110/11011/11011/01110/11011/11011/01110",
        "01110/11011/11011/01111/00011/00011/01110"
    };

    private readonly Ellipse[,] lights = new Ellipse[5, 35];
    private readonly SolidColorBrush ink = new(Colors.WhiteSmoke);
    private readonly SolidColorBrush accent = new(Color.FromRgb(255, 65, 72));
    private readonly System.Windows.Media.Effects.DropShadowEffect[] glows = new System.Windows.Media.Effects.DropShadowEffect[5];
    private string previous = "";

    public DotClock(StackPanel panel)
    {
        for (int position = 0; position < 5; position++)
        {
            bool colon = position == 2;
            int columns = colon ? 1 : 5;
            var cell = new Grid { Margin = new Thickness(3, 0, 3, 0) };
            var off = new UniformGrid { Rows = 7, Columns = columns };
            var on = new UniformGrid { Rows = 7, Columns = columns };

            // One glow per glyph. Unlit dots stay outside the effect.
            on.Effect = glows[position] = new System.Windows.Media.Effects.DropShadowEffect
            {
                ShadowDepth = 0,
                Color = colon ? Colors.Red : Colors.White,
                BlurRadius = colon ? 10 : 7,
                Opacity = colon ? 1 : 0.42
            };

            for (int i = 0; i < columns * 7; i++)
            {
                off.Children.Add(Dot(Brushes.Black, 0.32));
                var light = Dot(colon ? accent : ink,
                    colon && (i == 2 || i == 4) ? 1 : 0);
                lights[position, i] = light;
                on.Children.Add(light);
            }

            cell.Children.Add(off);
            cell.Children.Add(on);
            panel.Children.Add(cell);
        }
    }

    private static Ellipse Dot(Brush fill, double opacity) => new()
    {
        Width = 6.5, Height = 6.5, Margin = new Thickness(1.75),
        Fill = fill, Opacity = opacity
    };

    public void SetColors(ClockStyle style)
    {
        ink.Color = style.Foreground.Color;
        accent.Color = style.Highlight.Color;
        for (int i = 0; i < glows.Length; i++)
            glows[i].Color = i == 2 ? accent.Color : ink.Color;
    }

    public void Render(string time)
    {
        if (previous == time)
            return;

        for (int position = 0; position < time.Length; position++)
        {
            char digit = time[position];
            if (digit == ':' || (previous.Length > 0 && previous[position] == digit))
                continue;

            int index = 0;
            foreach (char bit in Digits[digit - '0'])
                if (bit != '/')
                    lights[position, index++].Opacity = bit == '1' ? 1 : 0;
        }

        previous = time;
    }
}
