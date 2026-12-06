using FFMpegCore;

namespace FFMpegDownloader.Interfaces;

public interface IFFMpegService
{
    Task<IMediaAnalysis> AnalyseAsync(IDownloadItem download,
                                      CancellationToken cancellationToken);

    Task<bool> DownloadAsync(IMediaAnalysis analysis,
                             IDownloadItem download,
                             CancellationToken cancellationToken);
}
