using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFMpegDownloader.Interfaces;
using System.Collections.ObjectModel;

namespace FFMpegDownloader.ViewModels;

public sealed partial class DownloadOptionsViewModel : ObservableObject, IDownloadOptions
{

    #region Propriétés observables

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddHeaderCommand))]
    public partial string HeaderName { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddHeaderCommand))]
    public partial string HeaderValue { get; set; } = string.Empty;

    public ObservableCollection<KeyValuePair<string, string>> Headers { get; } = [];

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

    IEnumerable<KeyValuePair<string, string>> IDownloadOptions.Headers => Headers;

    #endregion

    #region Commandes

    private bool CanAddHeader() => !string.IsNullOrWhiteSpace(HeaderName)
                                && !string.IsNullOrWhiteSpace(HeaderValue);

    [RelayCommand(CanExecute = nameof(CanAddHeader))]
    private void AddHeader()
    {
        KeyValuePair<string, string> header = new(HeaderName, HeaderValue);
        Headers.Add(header);
        HeaderName = string.Empty;
        HeaderValue = string.Empty;
    }

    [RelayCommand]
    private void DeleteHeader(KeyValuePair<string, string> header)
    {
        Headers.Remove(header);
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
