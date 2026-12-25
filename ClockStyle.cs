using System;
using System.Windows;
using System.Windows.Media;

namespace QuickClock;

// Each preset supplies a starting typeface. Changing fonts keeps the palette.
public sealed record ClockStyle(string Name, string Font, string Start, string End,
    string Ink, string Accent, int Radius, bool Bold = false)
{
    public static readonly ClockStyle[] All =
    {
        new("Original", "Dot Matrix", "#CA353941", "#D1101218", "#F5F5F5", "#FF4148", 22),
        new("Retro LCD", "Consolas", "#D1DBAD", "#9AA984", "#202C24", "#475636", 10, true),
        new("Bauhaus", "Arial", "#FFF7DF", "#F2E6CA", "#182443", "#F3391C", 5, true),
        new("Terminal", "Consolas", "#F00B2118", "#F0030C08", "#70FFAB", "#AAFF83", 8),
        new("Midnight", "Georgia", "#EE232943", "#F0101222", "#FFF1CD", "#F5B65C", 18),
        new("Sakura", "Segoe UI", "#FFF2F7", "#FABDD4", "#662746", "#C52663", 32, true),
        new("Synthwave", "Arial Black", "#F345124C", "#F0150E40", "#66F8FF", "#FF4CB9", 16),
        new("Amber LED", "Dot Matrix", "#F02C1910", "#F4110D09", "#FFB54B", "#FF692B", 12),
        new("Frost", "Segoe UI Light", "#DFE5F8FF", "#C99BC8EA", "#102A48", "#1164C2", 26)
    };

    public static ClockStyle Find(string name) => Array.Find(All, item => item.Name == name) ?? All[0];

    private static Color Parse(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    public SolidColorBrush Foreground { get; } = new(Parse(Ink));
    public SolidColorBrush Highlight { get; } = new(Parse(Accent));
    public LinearGradientBrush Background { get; } = new(Parse(Start), Parse(End), 65);
    public FontWeight Weight => Bold ? FontWeights.Bold : FontWeights.Normal;
}
