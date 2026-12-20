using FFMpegDownloader.Models;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FFMpegDownloader;

/// <summary>
/// Classe permettant de gérer les paramètres.
/// </summary>
public static class SettingsManager
{

    static SettingsManager()
    {
        if (File.Exists(FilePath))
        {
            string json = File.ReadAllText(FilePath);

            Settings = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions) ?? new();
        }
        else
        {
            Settings = new();
        }
    }

    #region Champs

    private static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "settings.json");

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        // Évite d'encoder les guillemets double
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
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
