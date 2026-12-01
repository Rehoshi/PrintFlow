using System.Text.Json;

namespace PrintFlow;

public sealed class SettingsService
{
    private static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrintFlow");
    private static readonly string SettingsPath = Path.Combine(Folder, "settings.json");
    private static readonly string LogPath = Path.Combine(Folder, "print-history.log");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public AppSettings Load()
    {
        try { return File.Exists(SettingsPath) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath), JsonOptions) ?? new() : new(); }
        catch { return new(); }
    }

    public void Save(AppSettings settings)
    {
        try { Directory.CreateDirectory(Folder); File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, JsonOptions)); } catch { }
    }

    public void Log(string message)
    {
        try { Directory.CreateDirectory(Folder); File.AppendAllText(LogPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\t{message}{Environment.NewLine}"); } catch { }
    }

    public string GetLogPath() => LogPath;
}
