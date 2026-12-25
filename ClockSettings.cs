using System;
using System.IO;
using System.Text.Json;

namespace QuickClock;

public sealed record ClockSettings(int Position = 1, int Size = 100,
    string Font = "Dot Matrix", bool TwelveHour = false, string? Display = null,
    double? CustomX = null, double? CustomY = null, string Theme = "Original",
    int TimeSize = 70, int DateSize = 16)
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
                return settings.CustomX is >= 0 and <= 1 && settings.CustomY is >= 0 and <= 1
                    ? settings : settings with { CustomX = null, CustomY = null };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // First run, unavailable file or invalid JSON. Keep v1 defaults.
        }
        return new();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
    }
}
