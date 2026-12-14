using FFMpegCore;
using FFMpegDownloader.Models;

namespace FFMpegDownloader.Interfaces;

/// <summary>
/// Analyse les médias distants et les télécharge avec FFMpeg.
/// </summary>
public interface IFFMpegService
{
    /// <summary>
    /// Analyse un téléchargement et renvoie ses informations de média.
    /// </summary>
    /// <param name="download">Le téléchargement à analyser.</param>
    /// <param name="cancellationToken">Un jeton d'annulation.</param>
    /// <returns>Un objet <see cref="IMediaAnalysis"/> représentant les informations du média analysé.</returns>
    Task<IMediaAnalysis> AnalyseAsync(DownloadItem download,
                                      CancellationToken cancellationToken);

    /// <summary>
    /// Télécharge un média.
    /// </summary>
    /// <param name="analysis">Les informations du média analysé.</param>
    /// <param name="download">Le téléchargement à exécuter.</param>
    /// <param name="cancellationToken">Un jeton d'annulation.</param>
    /// <returns>Un booléen indiquant si le téléchargement a réussi.</returns>
    Task<bool> DownloadAsync(IMediaAnalysis analysis,
                             DownloadItem download,
                             Action<string> onStandardError,
                             IProgress<TimeSpan> onTimeProgress,
                             IProgress<double> onPercentageProgress,
                             CancellationToken cancellationToken);
}
