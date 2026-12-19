using FFMpegDownloader.Interfaces;

namespace FFMpegDownloader.Models;

public sealed record DownloadItem(
    string Url,
    string OutputPath,
    DownloadOptions Options
) : IDownloadRequest
{
    IDownloadOptions IDownloadRequest.Options => Options;
}
