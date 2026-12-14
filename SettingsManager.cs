using FFMpegDownloader.Models;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace FFMpegDownloader;

public static class SettingsManager
{

    static SettingsManager()
    {
        if (File.Exists(FilePath))
        {
            string json = File.ReadAllText(FilePath);

            Settings = JsonSerializer.Deserialize<AppSettings>(json) ?? new();
        }
        else
        {
            Settings = new();
        }
    }

    #region Classes

    public sealed class AppSettings
    {

        public bool SetTitleWithFileName { get; set; }

        public bool WrapFFMpegConsole { get; set; }

        public IEnumerable<DownloadItem> Downloads { get; set; } = [];

    }

    #endregion

    #region Champs

    private static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "settings.json");

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        // Évite d'encoder les guillemets double
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    #endregion

    #region Propriétés

    public static AppSettings Settings { get; }

    #endregion

    #region Événements

    /// <summary>
    /// Événément déclenché juste avant la sauvegarde des paramètres.
    /// </summary>
    public static event Action? Saving;

    #endregion

    #region Méthodes

    /// <summary>
    /// Sauvegarde les paramètres.
    /// </summary>
    public static void Save()
    {
        Saving?.Invoke();

        string json = JsonSerializer.Serialize(Settings, SerializerOptions);

        File.WriteAllText(FilePath, json);
    }

    #endregion

}