using FFMpegCore;
using FFMpegDownloader.Interfaces;
using FFMpegDownloader.Models;
using System.Diagnostics;
using static FFMpegDownloader.Helpers.StringHelper;

namespace FFMpegDownloader.Services;

public sealed class FFMpegService : IFFMpegService
{
    public async Task<bool> IsFFMpegInstalled()
    {
        try
        {
            using Process process = new()
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "ffmpeg",
                    Arguments = "-version",
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();

            await process.WaitForExitAsync();

            return process.ExitCode == 0;
        }
        catch
        {
            // FFMpeg absent ou impossible à exécuter.
            return false;
        }
    }

    public async Task<bool> InstallAsync(CancellationToken cancellationToken)
    {
        try
        {
            using Process process = new()
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "winget",
                    Arguments = "install --id Gyan.FFmpeg.Essentials -e --accept-package-agreements --accept-source-agreements",
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                }
            };

            process.Start();
            await process.WaitForExitAsync(cancellationToken);

            // winget error --input -1978335189
            // 0x8a15002b : APPINSTALLER_CLI_ERROR_UPDATE_NOT_APPLICABLE
            // Aucune mise à jour applicable trouvée

            return process.ExitCode == 0 || process.ExitCode == -1978335189;
        }
        catch (OperationCanceledException)
        {
            Debug.WriteLine("Installation de FFMpeg annulée par l'utilisateur.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erreur lors de l'installation de FFMpeg via winget : {ex.Message}.");
        }

        return false;
    }

    public async Task<bool> RunAsync(DownloadRequest download,
                                     Action<string> outputNotifier,
                                     IProgress<TimeSpan> currentTimeNotifier,
                                     IProgress<TimeSpan> totalTimeNotifier,
                                     IProgress<double> progressNotifier,
                                     CancellationToken cancellationToken = default)
    {
        string customArguments = BuildCustomArguments(download);

        IMediaAnalysis mediaAnalysis = await FFProbe.AnalyseAsync(
            download.Url,
            customArguments: customArguments,
            cancellationToken: cancellationToken);

        totalTimeNotifier.Report(mediaAnalysis.Duration);

        FFMpegArgumentProcessor processor = FFMpegArguments
            .FromUrlInput(download.Url, options => options.WithCustomArgument(customArguments))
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

    private static string BuildCustomArguments(DownloadRequest download)
    {
        List<string> arguments = [
            "-allowed_extensions ALL",
            "-allowed_segment_extensions ALL",
            "-extension_picky 0"
        ];

        if (download.Options.Headers.Count > 0)
            arguments.Add($"-headers {BuildHeadersString(download.Options.Headers)}");

        return string.Join(Space, arguments);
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
