using FFMpegDownloader.Interfaces;

namespace FFMpegDownloader.Models;

public sealed class DownloadItem(string url,
                                 string outputPath,
                                 DownloadOptions options) : IDownloadRequest
{

    #region Propriétés

    public string Url { get; } = url;

    public string OutputPath { get; } = outputPath;

    public DownloadOptions Options { get; } = options;

    #endregion

    #region Propriétés calculées

    IDownloadOptions IDownloadRequest.Options => Options;

    #endregion

}
