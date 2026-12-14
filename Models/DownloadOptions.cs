using FFMpegDownloader.Interfaces;

namespace FFMpegDownloader.Models;

public sealed class DownloadOptions(IDictionary<string, string> headers,
                                    string title,
                                    string artist,
                                    string album,
                                    string date,
                                    string genre,
                                    string comment) : IDownloadOptions
{

    public IDictionary<string, string> Headers { get; } = headers;

    public string Title { get; } = title;

    public string Artist { get; } = artist;

    public string Album { get; } = album;

    public string Date { get; } = date;

    public string Genre { get; } = genre;

    public string Comment { get; } = comment;

}
