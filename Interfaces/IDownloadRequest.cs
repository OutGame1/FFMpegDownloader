namespace FFMpegDownloader.Interfaces;

public interface IDownloadRequest
{

    string Url { get; }

    string OutputPath { get; }

    IDownloadOptions Options { get; }

}
