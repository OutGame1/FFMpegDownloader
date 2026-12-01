using FFMpegDownloader.Models;

namespace FFMpegDownloader.Interfaces;

public interface IDownloadRequest
{
    Uri Url { get; }

    string OutputPath { get; }

    DownloadOptions Options { get; }

    IProgress<double> ProgressNotifier { get; }

    IProgress<TimeSpan> CurrentTimeNotifier { get; }

    void ReportConsole(string output);
}
