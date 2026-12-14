using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFMpegDownloader.Dialogs;
using FFMpegDownloader.Interfaces;
using FFMpegDownloader.Models;
using FFMpegDownloader.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Diagnostics;
using Wpf.Ui;
using Wpf.Ui.Controls;
using static FFMpegDownloader.SettingsManager;

namespace FFMpegDownloader.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{

    public MainViewModel(GlobalOptionsViewModel globalOptions,
                         IServiceScopeFactory scopeFactory,
                         ICurlParserService curlParserService,
                         IContentDialogService dialogService)
    {
        GlobalOptions = globalOptions;
        ScopeFactory = scopeFactory;
        CurlParserService = curlParserService;
        DialogService = dialogService;

        Saving += SaveDownloads;

        (FormDownload, Scope) = CreateDownload();

        Downloads = new(LoadDownloads());

        Downloads.CollectionChanged += (_, _) =>
        {
            StartQueueCommand.NotifyCanExecuteChanged();
            StopQueueCommand.NotifyCanExecuteChanged();
        };
    }

    #region Champs

    private readonly IServiceScopeFactory ScopeFactory;
    private IServiceScope Scope;
    private readonly ICurlParserService CurlParserService;
    private readonly IContentDialogService DialogService;
    private CancellationTokenSource? QueueCancellation;
    private DownloadItemViewModel? CurrentDownload;

    #endregion

    #region Propriétés

    public GlobalOptionsViewModel GlobalOptions { get; }

    #endregion

    #region Propriétés observables

    public ObservableCollection<DownloadItemViewModel> Downloads { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddToQueueCommand))]
    public partial DownloadItemViewModel FormDownload { get; set; }

    [ObservableProperty]
    public partial DownloadItemViewModel? SelectedDownload { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartQueueCommand))]
    [NotifyCanExecuteChangedFor(nameof(StopQueueCommand))]
    public partial bool IsQueueRunning { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLoading))]
    public partial string LoadingMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsScrollConsoleToEndButtonVisible { get; set; }

    #endregion

    #region Propriétés calculées

    public bool IsLoading => LoadingMessage.Length != 0;

    #endregion

    #region Événements

    /// <summary>
    /// Événements déclenché lorsque le téléchargement sélectionné change.
    /// </summary>
    public event Action<DownloadItemViewModel?, DownloadItemViewModel?>? SelectedDownloadChanged;

    /// <summary>
    /// Notifie les abonnés lorsque le téléchargement sélectionné change.
    /// </summary>
    /// <param name="oldValue">L'ancien téléchargement.</param>
    /// <param name="newValue">Le nouveau téléchargement.</param>
    partial void OnSelectedDownloadChanged(DownloadItemViewModel? oldValue, DownloadItemViewModel? newValue)
    {
        SelectedDownloadChanged?.Invoke(oldValue, newValue);
    }

    #endregion

    #region Commandes

    /// <summary>
    /// Indique si le téléchargement courant peut être ajouté à la file d'attente.
    /// </summary>
    /// <returns>Un booléen indiquant si le téléchargement courant peut être ajouté à la file d'attente.</returns>
    private bool CanAddToQueue() =>
            !string.IsNullOrWhiteSpace(FormDownload.Url)
         && !string.IsNullOrWhiteSpace(FormDownload.OutputPath)
         && Uri.TryCreate(FormDownload.Url, UriKind.Absolute, out Uri? uri)
         && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    /// <summary>
    /// Ajoute le téléchargement courant à la file d'attente.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanAddToQueue))]
    private void AddToQueue()
    {
        Downloads.Add(FormDownload);
        (FormDownload, Scope) = CreateDownload();
    }

    /// <summary>
    /// Indique si la file d'attente peut être démarrée.
    /// </summary>
    /// <returns>Un booléen indiquant si la file d'attente peut être démarrée.</returns>
    private bool CanStartQueue() => !IsQueueRunning && Downloads.Any(d => d.IsPending);

    /// <summary>
    /// Démarre la file d'attente et télécharge séquentiellement les éléments en attente.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanStartQueue))]
    private async Task StartQueueAsync()
    {
        if (IsQueueRunning)
            return;

        IsQueueRunning = true;
        QueueCancellation = new CancellationTokenSource();
        CancellationToken cancellationToken = QueueCancellation.Token;

        try
        {
            if (CurrentDownload is not null)
                await CurrentDownload.WaitForCompletion(cancellationToken);

            while (IsQueueRunning && !cancellationToken.IsCancellationRequested)
            {
                DownloadItemViewModel? download = Downloads.FirstOrDefault(d => d.IsPending);

                if (download == null)
                    break;

                Task downloadTask = download.StartDownload();
                await downloadTask.WaitAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // La file d'attente a été arrêtée.
        }
        finally
        {
            QueueCancellation.Dispose();
            QueueCancellation = null;
            IsQueueRunning = false;
        }
    }

    /// <summary>
    /// Comamnde qui demande confirmation avant d'arrêter la file d'attente.
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsQueueRunning))]
    private async Task StopQueue()
    {
        StopQueueConfirmationDialog dialog = new();

        ContentDialogResult result = await DialogService.ShowAsync(dialog, CancellationToken.None);

        if (result == ContentDialogResult.Primary)
            await StopQueueAsync(dialog.CancelCurrentDownload);
    }

    /// <summary>
    /// Affiche l'import cURL et applique l'URL et les en-têtes extraits.
    /// </summary>
    [RelayCommand]
    private void ImportCurl()
    {
        CurlImportWindow window = Scope.ServiceProvider.GetRequiredService<CurlImportWindow>();

        if (window.ShowDialog() != true)
            return;

        try
        {
            CurlRequest request = CurlParserService.Parse(window.CommandText);

            FormDownload.Url = request.Url;
            FormDownload.Options.Reset();

            foreach (KeyValuePair<string, string> header in request.Headers)
            {
                FormDownload.Options.Headers.Add(header);
            }
        }
        catch (Exception exception)
        {
            // TODO: Afficher un message d'erreur à l'utilisateur.
            Debug.WriteLine(exception.Message);
        }
    }

    #endregion

    #region Méthodes

    /// <summary>
    /// Crée un téléchargement.
    /// </summary>
    /// <returns>Un tuple contenant le téléchargement et son étendue de services.</returns>
    private (DownloadItemViewModel download, IServiceScope scope) CreateDownload()
    {
        IServiceScope scope = ScopeFactory.CreateScope();
        DownloadItemViewModel download =
            scope.ServiceProvider.GetRequiredService<DownloadItemViewModel>();

        download.DownloadStarted += () =>
        {
            SelectedDownload = download;
            CurrentDownload = download;
        };

        download.DownloadCompleted += () =>
        {
            CurrentDownload = null;
        };

        download.StatusChanged += StartQueueCommand.NotifyCanExecuteChanged;

        download.CanAddToQueueChanged += AddToQueueCommand.NotifyCanExecuteChanged;

        download.DeleteRequested += () =>
        {
            Downloads.Remove(download);
            scope.Dispose();
        };

        return (download, scope);
    }

    /// <summary>
    /// Arrête la file d'attente.
    /// </summary>
    /// <param name="cancelCurrentDownload">Indique si on souhaite annuler le téléchargement en cours.</param>
    public async Task StopQueueAsync(bool cancelCurrentDownload = false)
    {
        IsQueueRunning = false;
        QueueCancellation?.Cancel();

        if (cancelCurrentDownload)
            await CancelCurrentDownload();
    }

    /// <summary>
    /// Annule le téléchargement en cours.
    /// </summary>
    private async Task CancelCurrentDownload()
    {
        if (CurrentDownload is null || !CurrentDownload.IsBeingProcessed)
            return;

        try
        {
            LoadingMessage = "Annulation du téléchargement en cours...";

            CurrentDownload.CancelDownload();
            await CurrentDownload.WaitForCompletion();
        }
        finally
        {
            LoadingMessage = string.Empty;
        }
    }

    private IEnumerable<DownloadItemViewModel> LoadDownloads()
    {
        return Settings.Downloads.Select(item =>
        {
            (DownloadItemViewModel download, _) = CreateDownload();
            download.FromModel(item);
            return download;
        });
    }

    private void SaveDownloads()
    {
        Settings.Downloads = Downloads.Select(d => d.ToModel());
    }

    #endregion

}
