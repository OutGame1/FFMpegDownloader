using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFMpegCore;
using FFMpegDownloader.Enums;
using FFMpegDownloader.Factories;
using FFMpegDownloader.Interfaces;
using FFMpegDownloader.Models;
using FFMpegDownloader.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Forms;
using Wpf.Ui;

namespace FFMpegDownloader.ViewModels;

public sealed partial class MainViewModel : ObservableObject, IDisposable
{

    public MainViewModel(IServiceScopeFactory scopeFactory,
                         IFFMpegService ffmpegService,
                         ICurlParserService curlParserService,
                         IContentDialogService dialogService)
    {
        ScopeFactory = scopeFactory;
        Scope = scopeFactory.CreateScope();
        FFMpegService = ffmpegService;
        CurlParserService = curlParserService;
        DialogService = dialogService;
        DownloadOptionsViewModel = Scope.ServiceProvider.GetRequiredService<DownloadOptionsViewModel>();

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
    private readonly IContentDialogService DialogService;
    private DownloadOptionsViewModel DownloadOptionsViewModel;
    private CancellationTokenSource? QueueCancellation;
    private TaskCompletionSource? QueueCompletion;

    #endregion

    #region Propriétés observables

    public ObservableCollection<DownloadItemViewModel> Downloads { get; } = [];

    [ObservableProperty]
    public partial DownloadItemViewModel? SelectedDownload { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddToQueueCommand))]
    public partial string VideoUrl { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddToQueueCommand))]
    public partial string OutputPath { get; set; } = string.Empty;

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

    [RelayCommand]
    private void OpenDownloadOptions()
    {
        DownloadOptionsWindow window = Scope.ServiceProvider.GetRequiredService<DownloadOptionsWindow>();
        window.ShowDialog();
    }

    private bool CanAddToQueue() =>
        Uri.TryCreate(VideoUrl, UriKind.Absolute, out Uri? uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && OutputPath.Length > 0;

    [RelayCommand(CanExecute = nameof(CanAddToQueue))]
    private void AddToQueue()
    {
        DownloadItemViewModel download = new(Scope, this, DialogService)
        {
            Url = VideoUrl,
            OutputPath = OutputPath
        };

        Scope = ScopeFactory.CreateScope();

        // On récupère le dernier téléchargement actuel
        DownloadItemViewModel? lastDownload = Downloads.LastOrDefault();

        Downloads.Add(download);

        // Si le dernier téléchargement existait, on notifie qu'il peut être déplacé vers le bas
        lastDownload?.MoveDownCommand.NotifyCanExecuteChanged();

        VideoUrl = string.Empty;
        OutputPath = string.Empty;
        DownloadOptionsViewModel = Scope.ServiceProvider.GetRequiredService<DownloadOptionsViewModel>();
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
            // Utilisation d'une boucle for pour pouvoir ajouter
            // des téléchargements pendant l'exécution de la file.
            for (int i = 0; i < Downloads.Count; i++)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                await Download(Downloads[i], cancellationToken);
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
    private void BrowseOutputFile()
    {
        SaveFileDialog dialog = OutputFileDialogFactory.Create(OutputPath, VideoUrl);

        if (dialog.ShowDialog() == DialogResult.OK)
            OutputPath = dialog.FileName;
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

            VideoUrl = request.Url;
            DownloadOptionsViewModel.Reset();

            foreach (KeyValuePair<string, string> header in request.Headers)
            {
                HttpHeaderViewModel httpHeaderViewModel = Scope.ServiceProvider.GetRequiredService<HttpHeaderViewModel>();
                httpHeaderViewModel.Name = header.Key;
                httpHeaderViewModel.Value = header.Value;
                DownloadOptionsViewModel.Headers.Add(httpHeaderViewModel);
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

    public void Dispose()
    {
        Scope.Dispose();
    }

    #endregion

}
