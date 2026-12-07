namespace FFMpegDownloader.Interfaces;

/// <summary>
/// Expose les données et les notifications nécessaires au traitement d'un téléchargement.
/// </summary>
public interface IDownloadItem
{
    string Url { get; set; }

    string OutputPath { get; set; }

    IDownloadOptions Options { get; }

    IProgress<double> ProgressNotifier { get; }

    IProgress<TimeSpan> CurrentTimeNotifier { get; }

    /// <summary>
    /// Publie une sortie destinée à la console du téléchargement.
    /// </summary>
    /// <param name="output">La ligne à publier dans la console.</param>
    void ReportConsole(string output);
}
