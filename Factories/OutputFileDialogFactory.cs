using System.IO;
using System.Windows.Forms;
using static FFMpegDownloader.Helpers.StringHelper;

namespace FFMpegDownloader.Factories;

/// <summary>
/// Construit les boîtes de dialogue de sélection du fichier de sortie.
/// </summary>
public static class OutputFileDialogFactory
{

    #region Constantes

    private const string Mp4Extension = "mp4";
    private const string Mp4Filter = "MP4 (*.mp4)|*.mp4";
    private const string MkvExtension = "mkv";
    private const string MkvFilter = "Matroska (*.mkv)|*.mkv";

    #endregion

    #region Champs

    private static readonly OrderedDictionary<string, string> Formats = new()
    {
        [MkvExtension] = MkvFilter,
        [Mp4Extension] = Mp4Filter
    };

    private static readonly string Filter = string.Join(Pipe, Formats.Values);

    #endregion

    #region Méthodes

    /// <summary>
    /// Crée une boîte de dialogue adaptée au format de l'URL et au chemin courant.
    /// </summary>
    /// <param name="currentPath">Le chemin du téléchargement.</param>
    /// <param name="mediaUrl">L'URL du média.</param>
    /// <returns>Une instance de <see cref="SaveFileDialog"/> configurée.</returns>
    public static SaveFileDialog Create(string currentPath, string mediaUrl)
    {
        string extension = GetDefaultExtension(mediaUrl);

        return new SaveFileDialog
        {
            Filter = Filter,
            FilterIndex = Formats.IndexOf(extension) + 1,
            DefaultExt = extension,
            AddExtension = true,
            FileName = Path.GetFileName(currentPath)
        };
    }

    /// <summary>
    /// Détermine l'extension autorisée depuis l'URL.
    /// </summary>
    /// <param name="mediaUrl">L'URL du média.</param>
    /// <returns>L'extension récupéré.</returns>
    private static string GetDefaultExtension(string mediaUrl)
    {
        if (Uri.TryCreate(mediaUrl, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            string extension = Path.GetExtension(uri.AbsolutePath).TrimStart(Point);

            if (Formats.ContainsKey(extension))
                return extension;
        }

        // On utilise MKV par défaut.
        return MkvExtension;
    }

    #endregion

}
