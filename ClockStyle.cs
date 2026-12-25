using System;

namespace QuickClock;

public sealed record ClockStyle(string Name, string Font)
{
    public static readonly ClockStyle[] All =
    {
        new("Original", "Dot Matrix"),
        new("Lock Screen", "Segoe UI Semibold"),
        new("Flip", "Arial"),
        new("Bauhaus", "Arial"),
        new("Retro LCD", "Seven Segment"),
        new("Sakura", "Segoe Print"),
        new("Synthwave", "Arial Black"),
        new("Midnight", "Georgia"),
        new("Boarding Pass", "Consolas")
    };

    public static ClockStyle Find(string name) => Array.Find(All, item => item.Name == name) ?? All[0];
}
