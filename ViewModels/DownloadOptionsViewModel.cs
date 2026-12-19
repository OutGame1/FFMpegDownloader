using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFMpegDownloader.Collections;
using FFMpegDownloader.Interfaces;
using FFMpegDownloader.Models;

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

    public ObservableDictionary<string, string> Headers { get; set; } = new(StringComparer.OrdinalIgnoreCase);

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

    [ObservableProperty]
    public partial bool AllowUnrecognizedHlsSegments { get; set; }

    #endregion

    #region Propriétés calculées

    IDictionary<string, string> IDownloadOptions.Headers => Headers;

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
        Headers[HeaderName] = HeaderValue;
        HeaderName = string.Empty;
        HeaderValue = string.Empty;
    }

    /// <summary>
    /// Supprime l'en-tête fourni de la liste d'en-têtes.
    /// </summary>
    /// <param name="key">La clé de l'en-tête à supprimer.</param>
    [RelayCommand]
    private void DeleteHeader(string key)
    {
        Headers.Remove(key);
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
        AllowUnrecognizedHlsSegments = false;
    }

    public void FromModel(DownloadOptions options)
    {
        Headers = new(options.Headers, StringComparer.OrdinalIgnoreCase);
        Title = options.Title;
        Artist = options.Artist;
        Album = options.Album;
        Date = options.Date;
        Genre = options.Genre;
        Comment = options.Comment;
        AllowUnrecognizedHlsSegments = options.AllowUnrecognizedHlsSegments;
    }

    public DownloadOptions ToModel() => new(
        Headers,
        Title,
        Artist,
        Album,
        Date,
        Genre,
        Comment,
        AllowUnrecognizedHlsSegments
    );

    #endregion

}
