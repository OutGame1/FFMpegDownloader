namespace FFMpegDownloader.Models;

public sealed class DownloadItem(string url,
                                 string outputPath,
                                 DownloadOptions options)
{

    public string Url { get; } = url;

    public string OutputPath { get; } = outputPath;

    public DownloadOptions Options { get; } = options;

}
