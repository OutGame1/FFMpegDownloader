namespace FFMpegDownloader.Models;

public sealed class AppSettings
{

    public bool SetTitleWithFileName { get; set; }

    public bool AutoPasteCurlCommand { get; set; }

    public bool AutoRemoveCompletedDownloads { get; set; }

    public bool WrapFFMpegConsole { get; set; }

    public double ConsoleWidth { get; set; } = 1;

    public IEnumerable<DownloadItem> Downloads { get; set; } = [];

}
