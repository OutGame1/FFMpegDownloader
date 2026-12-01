using FFMpegCore;

namespace FFMpegDownloader.Interfaces;

public interface IFFMpegService
{
    Task<IMediaAnalysis> AnalyseAsync(IDownloadRequest download,
                                      CancellationToken cancellationToken);

    Task<bool> DownloadAsync(IMediaAnalysis analysis,
                             IDownloadRequest download,
                             CancellationToken cancellationToken);
}
