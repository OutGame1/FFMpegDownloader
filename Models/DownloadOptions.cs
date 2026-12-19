using FFMpegDownloader.Interfaces;

namespace FFMpegDownloader.Models;

public sealed record DownloadOptions(
    IDictionary<string, string> Headers,
    string Title,
    string Artist,
    string Album,
    string Date,
    string Genre,
    string Comment,
    bool AllowUnrecognizedHlsSegments
) : IDownloadOptions;
