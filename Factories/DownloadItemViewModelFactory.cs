using FFMpegDownloader.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FFMpegDownloader.Factories;

public static class DownloadItemViewModelFactory
{

    public static DownloadItemViewModel Create(IServiceProvider serviceProvider)
    {
        IServiceScope scope = serviceProvider.CreateScope();

        try
        {
            return ActivatorUtilities.CreateInstance<DownloadItemViewModel>(
                scope.ServiceProvider,
                scope);
        }
        catch
        {
            scope.Dispose();
            throw;
        }
    }

}
