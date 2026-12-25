using System;
using System.IO;
using System.Text.Json;

namespace QuickClock;

public sealed record ClockSettings(int Position = 1, int Size = 100,
    string Font = "Dot Matrix", bool TwelveHour = false, string? Display = null,
    double? CustomX = null, double? CustomY = null, string Theme = "Original",
    int TimeSize = 70, int DateSize = 16, int Schema = 1)
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "QuickClock", "overlay.json");

    public static ClockSettings Load()
    {
        try
        {
            var settings = JsonSerializer.Deserialize<ClockSettings>(File.ReadAllText(FilePath));
            if (settings is { Position: >= 0 and <= 8, Size: >= 50 and <= 200,
                              Font.Length: > 0 and <= 256, TimeSize: >= 40 and <= 84, DateSize: >= 12 and <= 20 })
            {
                settings = settings.Upgrade();
                return settings.CustomX is >= 0 and <= 1 && settings.CustomY is >= 0 and <= 1
                    ? settings : settings with { CustomX = null, CustomY = null };
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // First run, unavailable file or invalid JSON. Keep v1 defaults.
        }
        return new();
    }

    // Only replace the old default font. Keep explicit overrides and placement.
    internal ClockSettings Upgrade()
    {
        var (name, previousFont) = Theme switch
        {
            "Frost" => ("Lock Screen", "Segoe UI Light"),
            "Terminal" => ("Retro LCD", "Consolas"),
            "Amber LED" => ("Original", "Dot Matrix"),
            "Retro LCD" when Schema < 2 => ("Retro LCD", "Consolas"),
            "Sakura" when Schema < 2 => ("Sakura", "Segoe UI"),
            _ => (Theme, "")
        };
        var style = ClockStyle.Find(name);
        return this with { Theme = style.Name, Font = Font == previousFont ? style.Font : Font, Schema = 2 };
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this with { Schema = 2 }));
    }
}
