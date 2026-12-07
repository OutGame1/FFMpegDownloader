namespace FFMpegDownloader.Interfaces;

/// <summary>
/// Expose les en-têtes HTTP et métadonnées associés à un téléchargement.
/// </summary>
public interface IDownloadOptions
{
    IEnumerable<KeyValuePair<string, string>> Headers { get; }

    string Title { get; }

    string Artist { get; }

    string Album { get; }

    string Date { get; }

    string Genre { get; }

    string Comment { get; }
}
