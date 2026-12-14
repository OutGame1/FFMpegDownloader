namespace FFMpegDownloader.Models;

public sealed class AppSettings
{

    public bool SetTitleWithFileName { get; set; }

    public bool WrapFFMpegConsole { get; set; }

    public IEnumerable<DownloadItem> Downloads { get; set; } = [];

}
