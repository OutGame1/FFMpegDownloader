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

    /// <summary>
    /// Vérifie que le nom et la valeur d'en-tête sont renseignés.
    /// </summary>
    /// <returns>Un booléen indiquant si on peut ajouter un en-tête</returns>
    private bool CanAddHeader() => !string.IsNullOrWhiteSpace(HeaderName)
                                && !string.IsNullOrWhiteSpace(HeaderValue);

    /// <summary>
    /// Ajoute l'en-tête saisi puis vide les champs de saisie.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanAddHeader))]
    private void AddHeader()
    {
        KeyValuePair<string, string> header = new(HeaderName, HeaderValue);
        Headers.Add(header);
        HeaderName = string.Empty;
        HeaderValue = string.Empty;
    }

    /// <summary>
    /// Supprime l'en-tête fourni de la liste d'en-têtes.
    /// </summary>
    /// <param name="header">L'en-tête à supprimer.</param>
    [RelayCommand]
    private void DeleteHeader(KeyValuePair<string, string> header)
    {
        Headers.Remove(header);
    }

    #endregion

    #region Méthodes

    /// <summary>
    /// Efface tous les en-têtes et réinitialise les métadonnées.
    /// </summary>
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
