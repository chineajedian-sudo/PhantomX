using System.Text.Json;
using PhantomX.Models;

namespace PhantomX.Services;

public static class SettingsService
{
    static readonly string Dir = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PhantomX");
    static readonly string FilePath = System.IO.Path.Combine(Dir, "settings.json");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    static Timer? _debounce;

    public static AppSettings Current { get; private set; } = new();

    public static void Load()
    {
        try
        {
            if (File.Exists(FilePath))
                Current = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch (Exception ex) { Log.Write("Settings load failed: " + ex.Message); Current = new AppSettings(); }

        Current.PropertyChanged += (_, _) => ScheduleSave();
    }

    static void ScheduleSave()
    {
        _debounce?.Dispose();
        _debounce = new Timer(_ => Save(), null, 500, Timeout.Infinite);
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, Json));
        }
        catch (Exception ex) { Log.Write("Settings save failed: " + ex.Message); }
    }
}
