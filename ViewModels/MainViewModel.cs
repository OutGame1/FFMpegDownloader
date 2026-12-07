using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFMpegCore;
using FFMpegDownloader.Enums;
using FFMpegDownloader.Interfaces;
using FFMpegDownloader.Models;
using FFMpegDownloader.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Diagnostics;

namespace FFMpegDownloader.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{

    public MainViewModel(IServiceScopeFactory scopeFactory,
                         IFFMpegService ffmpegService,
                         ICurlParserService curlParserService)
    {
        ScopeFactory = scopeFactory;
        FFMpegService = ffmpegService;
        CurlParserService = curlParserService;

        (CurrentDownload, Scope) = CreateDownload();

        Downloads.CollectionChanged += (_, _) =>
        {
            StartQueueCommand.NotifyCanExecuteChanged();
            StopQueueCommand.NotifyCanExecuteChanged();
        };
    }

    #region Champs

    private readonly IServiceScopeFactory ScopeFactory;
    private IServiceScope Scope;
    private readonly IFFMpegService FFMpegService;
    private readonly ICurlParserService CurlParserService;
    private CancellationTokenSource? QueueCancellation;
    private TaskCompletionSource? QueueCompletion;

    #endregion

    #region Propriétés observables

    public ObservableCollection<DownloadItemViewModel> Downloads { get; } = [];

    [ObservableProperty]
    public partial DownloadItemViewModel CurrentDownload { get; set; }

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

    [ObservableProperty]
    public partial bool WrapFFMpegConsole { get; set; }

    #endregion

    #region Propriétés calculées

    public bool IsLoading => LoadingMessage.Length != 0;

    #endregion

    #region Événements

    public event Action<DownloadItemViewModel?, DownloadItemViewModel?>? SelectedDownloadChanged;

    partial void OnSelectedDownloadChanged(DownloadItemViewModel? oldValue, DownloadItemViewModel? newValue)
    {
        SelectedDownloadChanged?.Invoke(oldValue, newValue);
    }

    #endregion

    #region Commandes

    private bool CanAddToQueue() =>
            !string.IsNullOrWhiteSpace(CurrentDownload.Url)
         && !string.IsNullOrWhiteSpace(CurrentDownload.OutputPath)
         && Uri.TryCreate(CurrentDownload.Url, UriKind.Absolute, out Uri? uri)
         && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    [RelayCommand(CanExecute = nameof(CanAddToQueue))]
    private void AddToQueue()
    {
        Downloads.Add(CurrentDownload);
        (CurrentDownload, Scope) = CreateDownload();

        // Vu qu'on recréer une instance d'un téléchargement,
        // on rafraîchit la commande pour griser le bouton
        AddToQueueCommand.NotifyCanExecuteChanged();
    }

    private bool CanStartQueue() => !IsQueueRunning && Downloads.Any(d => d.Status == DownloadStatus.Pending);

    [RelayCommand(CanExecute = nameof(CanStartQueue))]
    private async Task StartQueueAsync()
    {
        if (IsQueueRunning)
            return;

        IsQueueRunning = true;
        QueueCancellation = new CancellationTokenSource();
        QueueCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        CancellationToken cancellationToken = QueueCancellation.Token;

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                DownloadItemViewModel? download = Downloads.FirstOrDefault(d => d.Status == DownloadStatus.Pending);

                if (download == null)
                    break;

                await Download(download, cancellationToken);
            }
        }
        finally
        {
            QueueCancellation.Dispose();
            QueueCancellation = null;
            IsQueueRunning = false;
            QueueCompletion.TrySetResult();
            QueueCompletion = null;
        }
    }

    [RelayCommand(CanExecute = nameof(IsQueueRunning))]
    public async Task StopQueueAsync()
    {
        if (!IsQueueRunning)
            return;

        try
        {
            LoadingMessage = "Arrêt de la file d'attente...";

            Task? completionTask = QueueCompletion?.Task;

            QueueCancellation?.Cancel();

            if (completionTask is not null)
                await completionTask;
        }
        finally
        {
            LoadingMessage = string.Empty;
        }
    }

    [RelayCommand]
    private void ImportCurl()
    {
        CurlImportWindow window = Scope.ServiceProvider.GetRequiredService<CurlImportWindow>();

        if (window.ShowDialog() != true)
            return;

        try
        {
            CurlRequest request = CurlParserService.Parse(window.CommandText);

            CurrentDownload.Url = request.Url;
            CurrentDownload.Options.Reset();

            foreach (KeyValuePair<string, string> header in request.Headers)
            {
                CurrentDownload.Options.Headers.Add(header);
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

    private (DownloadItemViewModel download, IServiceScope scope) CreateDownload()
    {
        IServiceScope scope = ScopeFactory.CreateScope();
        DownloadItemViewModel download =
            scope.ServiceProvider.GetRequiredService<DownloadItemViewModel>();

        download.CanAddToQueueChanged += AddToQueueCommand.NotifyCanExecuteChanged;

        download.DeleteRequested += () =>
        {
            Downloads.Remove(download);
            scope.Dispose();
        };

        return (download, scope);
    }

    private async Task Download(DownloadItemViewModel download, CancellationToken cancellationToken)
    {
        if (download.Status != DownloadStatus.Pending)
            return;

        try
        {
            download.Status = DownloadStatus.Analyzing;
            download.Progress = 0;
            download.ClearConsole();
            SelectedDownload = download;

            IMediaAnalysis analysis = await FFMpegService.AnalyseAsync(download,
                                                                       cancellationToken);

            download.TotalTime = analysis.Duration;
            download.Status = DownloadStatus.Downloading;

            bool success = await FFMpegService.DownloadAsync(analysis,
                                                             download,
                                                             cancellationToken);

            if (success)
                download.Status = DownloadStatus.Completed;
            else if (cancellationToken.IsCancellationRequested)
                download.Status = DownloadStatus.Paused;
            else
                download.Status = DownloadStatus.Failed;
        }
        catch (Exception ex)
        {
            download.Status = DownloadStatus.Failed;
            download.ReportConsole(ex.Message);
        }
    }

    #endregion

}
