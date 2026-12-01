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

    public Task<IMediaAnalysis> AnalyseAsync(IDownloadRequest download,
                                             CancellationToken cancellationToken)
    {
        string headersArgument = $"-headers {BuildHeadersString(download.Options.Headers)}";

        return FFProbe.AnalyseAsync(
            uri: download.Url,
            customArguments: headersArgument,
            cancellationToken: cancellationToken);
    }

    public async Task<bool> DownloadAsync(IMediaAnalysis analysis,
                                          IDownloadRequest download,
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
            cancellationToken: cancellationToken);

        return result.Success;
    }

    private static string BuildHeadersString(IDictionary<string, string> headers)
    {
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
