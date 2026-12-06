using FFMpegCore;
using FFMpegDownloader.Interfaces;
using System.IO;
using static FFMpegDownloader.Helpers.StringHelper;

namespace FFMpegDownloader.Services;

public sealed class FFMpegService : IFFMpegService
{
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
    public const string NoCacheHeaderValue = "no-cache";
    public const string TitleMetadataKey = "title";
    public const string ArtistMetadataKey = "artist";
    public const string AlbumMetadataKey = "album";
    public const string DateMetadataKey = "date";
    public const string GenreMetadataKey = "genre";
    public const string CommentMetadataKey = "comment";

    #endregion

    public Task<IMediaAnalysis> AnalyseAsync(IDownloadItem download,
                                             CancellationToken cancellationToken)
    {
        string headersArgument = $"-headers {BuildHeadersString(download.Options.Headers)}";

        return FFProbe.AnalyseAsync(
            uri: new Uri(download.Url),
            customArguments: headersArgument,
            cancellationToken: cancellationToken);
    }

    public async Task<bool> DownloadAsync(IMediaAnalysis analysis,
                                          IDownloadItem download,
                                          CancellationToken cancellationToken)
    {
        string headersArgument = $"-headers {BuildHeadersString(download.Options.Headers)}";

        FFMpegArgumentProcessor processor = FFMpegArguments
            .FromUrlInput(download.Url, options => options.WithCustomArgument(headersArgument))
            .OutputToFile(download.OutputPath, overwrite: true, options => options
                .CopyStreams()
                .WithMetadata(TitleMetadataKey, download.Options.Title)
                .WithMetadata(ArtistMetadataKey, download.Options.Artist)
                .WithMetadata(AlbumMetadataKey, download.Options.Album)
                .WithMetadata(DateMetadataKey, download.Options.Date)
                .WithMetadata(GenreMetadataKey, download.Options.Genre)
                .WithMetadata(CommentMetadataKey, download.Options.Comment))
            .NotifyOnStandardError(download.ReportConsole)
            .NotifyOnProgress(download.CurrentTimeNotifier)
            .NotifyOnPercentageProgress(download.ProgressNotifier, analysis.Duration);

        FFMpegResult result = await processor.ProcessAsynchronously(
            throwOnError: false,
            cancellationToken: cancellationToken);

        return result.Success;
    }

    private static string BuildHeadersString(IEnumerable<IHttpHeader> headersList)
    {
        Dictionary<string, string> headers = headersList
            .Where(header => !string.IsNullOrWhiteSpace(header.Name)
                          && !string.IsNullOrWhiteSpace(header.Value))
            .ToDictionary(header => header.Name,
                          header => header.Value,
                          StringComparer.OrdinalIgnoreCase);

        // Ajuste les en-têtes de cache pour forcer le téléchargement
        headers.Remove(IfModifiedSinceHeader);
        headers.Remove(IfNoneMatchHeader);
        headers[CacheControlHeader] = NoCacheHeaderValue;
        headers[PragmaHeader] = NoCacheHeaderValue;

        IEnumerable<string> headerLines =
            headers.Select(header => $"{header.Key}: {header.Value}");

        string headersString = string.Join(CrLf, headerLines) + CrLf;

        return QuoteArgument(headersString);
    }
}
