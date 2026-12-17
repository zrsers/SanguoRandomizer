using System.Text.Json;

namespace SanguoRandomizer;

public sealed class Settings
{
    public string GameDir { get; set; } = "";
    public string QuotesPath { get; set; } = "";
    public string PlaceNamesPath { get; set; } = "";
    public string OutputDir { get; set; } = "";
    public bool OverwriteGame { get; set; }
    public bool RandomizePlaceNames { get; set; }
    public int MaxQuoteLength { get; set; } = 80;
    public int MaxPlaceLength { get; set; } = 16;
    public string Seed { get; set; } = "";
    public List<string> Languages { get; set; } = new() { "zhoTW", "zhoCN" };

    private static string FilePath => Path.Combine(AppContext.BaseDirectory, "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
        }
        catch { /* ignore broken settings */ }
        return new Settings();
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { /* not fatal */ }
    }
}
