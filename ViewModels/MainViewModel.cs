using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFMpegDownloader.Enums;
using FFMpegDownloader.Interfaces;
using FFMpegDownloader.Models;
using FFMpegDownloader.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Data;
using static FFMpegDownloader.SettingsManager;

namespace FFMpegDownloader.ViewModels;

public sealed partial class MainViewModel : ObservableObject, IAsyncDisposable
{

    public MainViewModel(GlobalOptionsViewModel globalOptions,
                         IServiceScopeFactory scopeFactory,
                         ICurlParserService curlParserService)
    {
        GlobalOptions = globalOptions;
        ScopeFactory = scopeFactory;
        CurlParserService = curlParserService;

        Saving += SaveDownloads;

        (FormDownload, Scope) = CreateDownload();

        Downloads = new(LoadDownloads());
        Downloads.CollectionChanged += OnDownloadsCollectionChanged;

        DownloadsView = CollectionViewSource.GetDefaultView(Downloads);
        DownloadsView.Filter = FilterDownloads;

        QueueWorker = ProcessQueueAsync(WorkerCancellation.Token);
    }

    #region Champs

    private readonly IServiceScopeFactory ScopeFactory;
    private IServiceScope Scope;
    private readonly ICurlParserService CurlParserService;
    private DownloadItemViewModel? CurrentDownload;
    private readonly SemaphoreSlim QueueSignal = new(0, 1);
    private readonly CancellationTokenSource WorkerCancellation = new();
    private readonly Task QueueWorker;

    #endregion

    #region Propriétés

    public GlobalOptionsViewModel GlobalOptions { get; }

    public ICollectionView DownloadsView { get; }

    #endregion

    #region Propriétés observables

    public ObservableCollection<DownloadItemViewModel> Downloads { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddToQueueCommand))]
    public partial DownloadItemViewModel FormDownload { get; set; }

    [ObservableProperty]
    public partial DownloadItemViewModel? SelectedDownload { get; set; }

    [ObservableProperty]
    public partial DownloadStatus? SelectedStatusFilter { get; set; }

    [ObservableProperty]
    public partial bool AutoDownload { get; set; }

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

    partial void OnAutoDownloadChanged(bool value)
    {
        if (value)
            SignalQueue();
    }

    partial void OnSelectedStatusFilterChanged(DownloadStatus? value)
    {
        DownloadsView.Refresh();
    }

    private void OnDownloadsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Add:
                SignalQueue();
                break;
            default:
                break;
        }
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

        download.StatusChanged += (status) =>
        {
            if (status is DownloadStatus.Pending)
                SignalQueue();
        };

        download.CanAddToQueueChanged += AddToQueueCommand.NotifyCanExecuteChanged;

        download.Disposing += () =>
        {
            Downloads.Remove(download);
            scope.Dispose();
        };

        return (download, scope);
    }

    private async Task ProcessQueueAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                // Attend passivement un signal.
                await QueueSignal.WaitAsync(cancellationToken);

                while (AutoDownload && !cancellationToken.IsCancellationRequested)
                {
                    if (CurrentDownload is not null)
                        await CurrentDownload.WaitForCompletion(cancellationToken);

                    if (!AutoDownload)
                        break;

                    DownloadItemViewModel? download =
                        Downloads.FirstOrDefault(d => d.IsPending);

                    if (download is null)
                        break;

                    await download.StartDownload();
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Arrêt définitif du worker.
        }
    }

    private void SignalQueue()
    {
        try
        {
            QueueSignal.Release();
        }
        catch (SemaphoreFullException)
        {
            // Un signal est déjà en attente.
        }
    }

    private bool FilterDownloads(object obj) => obj is DownloadItemViewModel download
                                             && (SelectedStatusFilter is null || download.Status == SelectedStatusFilter);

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

    public async ValueTask DisposeAsync()
    {
        AutoDownload = false;

        try
        {
            if (CurrentDownload is not null && CurrentDownload.IsBeingProcessed)
            {
                LoadingMessage = "Annulation du téléchargement en cours...";
                CurrentDownload.CancelDownload();
                await CurrentDownload.WaitForCompletion();
            }

            WorkerCancellation.Cancel();
            await QueueWorker;
        }
        finally
        {
            LoadingMessage = string.Empty;
            WorkerCancellation.Dispose();
            QueueSignal.Dispose();
        }
    }

    #endregion

}
