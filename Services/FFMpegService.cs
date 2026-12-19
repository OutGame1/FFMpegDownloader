using FFMpegCore;
using FFMpegDownloader.Interfaces;
using System.IO;
using static FFMpegDownloader.Helpers.StringHelper;

namespace FFMpegDownloader.Services;

public sealed class FFMpegService : IFFMpegService
{
    /// <summary>
    /// Configure le dossier contenant les exécutables FFMpeg.
    /// </summary>
    static FFMpegService()
    {
        GlobalFFOptions.Configure(options =>
        {
            options.BinaryFolder = Path.Combine(AppContext.BaseDirectory, "ffmpeg");
        });
    }

    #region Constantes

    public const string IfModifiedSinceHeader = "if-modified-since";
    public const string IfNoneMatchHeader = "if-none-match";
    public const string CacheControlHeader = "cache-control";
    public const string PragmaHeader = "pragma";
    public const string RangeHeader = "range";
    public const string NoCacheHeaderValue = "no-cache";
    public const string TitleMetadataKey = "title";
    public const string ArtistMetadataKey = "artist";
    public const string AlbumMetadataKey = "album";
    public const string DateMetadataKey = "date";
    public const string GenreMetadataKey = "genre";
    public const string CommentMetadataKey = "comment";

    #endregion

    public Task<IMediaAnalysis> AnalyseAsync(IDownloadRequest download,
                                             CancellationToken cancellationToken)
    {
        return FFProbe.AnalyseAsync(
            uri: new Uri(download.Url),
            customArguments: BuildArguments(download),
            cancellationToken: cancellationToken);
    }

    public async Task<bool> DownloadAsync(IMediaAnalysis analysis,
                                          IDownloadRequest download,
                                          Action<string> onStandardError,
                                          IProgress<TimeSpan> onTimeProgress,
                                          IProgress<double> onPercentageProgress,
                                          CancellationToken cancellationToken)
    {
        FFMpegArgumentProcessor processor = FFMpegArguments
            .FromUrlInput(download.Url, options => options.WithCustomArgument(BuildArguments(download)))
            .OutputToFile(download.OutputPath, overwrite: true, options => options
                .CopyStreams()
                .WithMetadata(TitleMetadataKey, download.Options.Title)
                .WithMetadata(ArtistMetadataKey, download.Options.Artist)
                .WithMetadata(AlbumMetadataKey, download.Options.Album)
                .WithMetadata(DateMetadataKey, download.Options.Date)
                .WithMetadata(GenreMetadataKey, download.Options.Genre)
                .WithMetadata(CommentMetadataKey, download.Options.Comment))
            .NotifyOnStandardError(onStandardError)
            .NotifyOnProgress(onTimeProgress)
            .NotifyOnPercentageProgress(onPercentageProgress, analysis.Duration);

        FFMpegResult result = await processor.ProcessAsynchronously(
            throwOnError: false,
            cancellationToken: cancellationToken);

        return result.Success;
    }

    /// <summary>
    /// Construis les arguments FFMpeg à partir du téléchargement.
    /// </summary>
    /// <param name="download">Le téléchargement.</param>
    /// <returns>Une chaîne de caractères représentant les arguments FFMpeg.</returns>
    private static string BuildArguments(IDownloadRequest download)
    {
        List<string> arguments = [
            $"-headers {BuildHeadersString(download.Options.Headers)}"
        ];

        if (download.Options.AllowUnrecognizedHlsSegments)
        {
            arguments.AddRange("-allowed_segment_extensions ALL",
                               "-extension_picky 0");
        }

        return string.Join(Space, arguments);
    }

    /// <summary>
    /// Prépare les en-têtes FFMpeg en neutralisant les directives de cache conditionnel.
    /// </summary>
    /// <param name="headers">Les en-têtes à préparer.</param>
    /// <returns>
    /// Une chaîne de caractère représentant les en-têtes séparés par des retours à la ligne.
    /// </returns>
    private static string BuildHeadersString(IDictionary<string, string> headers)
    {
        Dictionary<string, string> headersCopy = new(headers, StringComparer.OrdinalIgnoreCase);

        // Ajuste les en-têtes de cache pour forcer le téléchargement
        headersCopy.Remove(IfModifiedSinceHeader);
        headersCopy.Remove(IfNoneMatchHeader);
        headersCopy[CacheControlHeader] = NoCacheHeaderValue;
        headersCopy[PragmaHeader] = NoCacheHeaderValue;

        // Supprime l'en-tête range pour ne pas télécharger qu'une partie du média
        headersCopy.Remove(RangeHeader);

        IEnumerable<string> headerLines =
            headersCopy.Select(header => $"{header.Key}: {header.Value}");

        string headersString = string.Join(CrLf, headerLines) + CrLf;

        return QuoteArgument(headersString);
    }

}
