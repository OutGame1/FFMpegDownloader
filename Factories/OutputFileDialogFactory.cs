using System.IO;
using System.Windows.Forms;
using static FFMpegDownloader.Helpers.StringHelper;

namespace FFMpegDownloader.Factories;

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

    private static string GetDefaultExtension(string mediaUrl)
    {
        if (Uri.TryCreate(mediaUrl, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            string extension = Path.GetExtension(uri.AbsolutePath).TrimStart(Point);

            if (Formats.ContainsKey(extension))
                return extension;
        }

        return MkvExtension;
    }

    #endregion

}
