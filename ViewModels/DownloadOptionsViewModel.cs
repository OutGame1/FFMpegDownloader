using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFMpegDownloader.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;

namespace FFMpegDownloader.ViewModels;

public sealed partial class DownloadOptionsViewModel : ObservableObject, IDownloadOptions
{
    public DownloadOptionsViewModel(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }

    #region Champs

    private readonly IServiceProvider ServiceProvider;

    #endregion

    #region Propriétés observables

    public ObservableCollection<HttpHeaderViewModel> Headers { get; } = [];

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Artist { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Album { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Date { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Genre { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Comment { get; set; } = string.Empty;

    #endregion

    #region Propriétés calculées

    IEnumerable<IHttpHeader> IDownloadOptions.Headers => Headers;

    #endregion

    #region Commandes

    [RelayCommand]
    private void AddHeader()
    {
        HttpHeaderViewModel httpHeaderViewModel = ServiceProvider.GetRequiredService<HttpHeaderViewModel>();
        Headers.Add(httpHeaderViewModel);
    }

    #endregion

    #region Méthodes

    public void Reset()
    {
        Headers.Clear();
        Title = string.Empty;
        Artist = string.Empty;
        Album = string.Empty;
        Date = string.Empty;
        Genre = string.Empty;
        Comment = string.Empty;
    }

    #endregion

}
