using FFMpegDownloader.Enums;
using FFMpegDownloader.Interfaces;

namespace FFMpegDownloader.Models;

public sealed record DownloadItem(
    string Url,
    string OutputPath,
    double Progress,
    TimeSpan CurrentTime,
    TimeSpan TotalTime,
    long TotalBytes,
    DownloadStatus Status,
    DownloadOptions Options
) : IDownloadRequest
{
    IDownloadOptions IDownloadRequest.Options => Options;
}
