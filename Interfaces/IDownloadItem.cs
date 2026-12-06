namespace FFMpegDownloader.Interfaces;

public interface IDownloadItem
{
    string Url { get; set; }

    string OutputPath { get; set; }

    IDownloadOptions Options { get; }

    IProgress<double> ProgressNotifier { get; }

    IProgress<TimeSpan> CurrentTimeNotifier { get; }

    void ReportConsole(string output);
}
