using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFMpegDownloader.Interfaces;

namespace FFMpegDownloader.ViewModels;

public sealed partial class HttpHeaderViewModel : ObservableObject, IHttpHeader
{
    public HttpHeaderViewModel(DownloadOptionsViewModel downloadOptionsViewModel)
    {
        DownloadOptionsViewModel = downloadOptionsViewModel;
    }

    #region Champs

    private readonly DownloadOptionsViewModel DownloadOptionsViewModel;

    #endregion

    #region Propriétés observables

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Value { get; set; } = string.Empty;

    #endregion

    #region Commandes

    [RelayCommand]
    private void Delete()
    {
        DownloadOptionsViewModel.Headers.Remove(this);
    }

    #endregion
}
