namespace FFMpegDownloader.Interfaces;

public interface IDownloadOptions
{
    IEnumerable<IHttpHeader> Headers { get; }

    string Title { get; set; }

    string Artist { get; set; }

    string Album { get; set; }

    string Date { get; set; }

    string Genre { get; set; }

    string Comment { get; set; }
}
