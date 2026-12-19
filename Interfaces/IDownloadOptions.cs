namespace FFMpegDownloader.Interfaces;

public interface IDownloadOptions
{

    IDictionary<string, string> Headers { get; }

    string Title { get; }

    string Artist { get; }

    string Album { get; }

    string Date { get; }

    string Genre { get; }

    string Comment { get; }

    bool AllowUnrecognizedHlsSegments { get; }

}
