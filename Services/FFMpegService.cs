using FFMpegCore;
using FFMpegDownloader.Interfaces;
using FFMpegDownloader.Models;
using System.IO;
using static FFMpegDownloader.Helpers.StringHelper;

namespace FFMpegDownloader.Services;

public sealed class FFMpegService : IFFMpegService
{
    static FFMpegService()
    {

        GlobalFFOptions.Configure(options =>
        {
#if DEBUG
            options.BinaryFolder = Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\Dependencies\ffmpeg");
#else
        options.BinaryFolder = Path.Combine(AppContext.BaseDirectory, "ffmpeg");
#endif
        });
    }

    public async Task<bool> RunAsync(DownloadRequest download,
                                     Action<string> outputNotifier,
                                     IProgress<TimeSpan> currentTimeNotifier,
                                     IProgress<TimeSpan> totalTimeNotifier,
                                     IProgress<double> progressNotifier,
                                     CancellationToken cancellationToken = default)
    {
        string headersArgument = $"-headers {BuildHeadersString(download.Options.Headers)}";

        IMediaAnalysis mediaAnalysis = await FFProbe.AnalyseAsync(
            download.Url,
            customArguments: headersArgument,
            cancellationToken: cancellationToken);

        totalTimeNotifier.Report(mediaAnalysis.Duration);

        FFMpegArgumentProcessor processor = FFMpegArguments
            .FromUrlInput(download.Url, options => options.WithCustomArgument(headersArgument))
            .OutputToFile(download.OutputPath, overwrite: true, options => options
                .CopyStreams()
                .WithMetadata("title", download.Options.Title)
                .WithMetadata("artist", download.Options.Artist)
                .WithMetadata("album", download.Options.Album)
                .WithMetadata("date", download.Options.Date)
                .WithMetadata("genre", download.Options.Genre)
                .WithMetadata("comment", download.Options.Comment))
            .NotifyOnStandardError(outputNotifier)
            .NotifyOnProgress(currentTimeNotifier)
            .NotifyOnPercentageProgress(progressNotifier, mediaAnalysis.Duration);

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
