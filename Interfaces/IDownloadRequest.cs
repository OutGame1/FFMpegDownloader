using FFMpegDownloader.Models;

namespace FFMpegDownloader.Interfaces;

public interface IDownloadRequest
{
    Uri Url { get; set; }

    string OutputPath { get; set; }

    DownloadOptions Options { get; }

    IProgress<double> ProgressNotifier { get; }

    IProgress<TimeSpan> CurrentTimeNotifier { get; }

    void ReportConsole(string output);
}
