using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFMpegCore;
using FFMpegDownloader.Dialogs;
using FFMpegDownloader.Enums;
using FFMpegDownloader.Factories;
using FFMpegDownloader.Helpers;
using FFMpegDownloader.Interfaces;
using FFMpegDownloader.Models;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace FFMpegDownloader.ViewModels;

public sealed partial class DownloadItemViewModel : ObservableObject, IDownloadRequest, IDisposable
{

    public DownloadItemViewModel(IServiceProvider serviceProvider,
                                 GlobalOptionsViewModel globalOptions,
                                 DownloadOptionsViewModel options,
                                 IFFMpegService ffmpegService,
                                 IContentDialogService dialogService)
    {
        ServiceProvider = serviceProvider;
        GlobalOptions = globalOptions;
        FFMpegService = ffmpegService;
        DialogService = dialogService;
        Options = options;

        CurrentTimeNotifier = new Progress<TimeSpan>(value => CurrentTime = value);
        PercentageNotifier = new Progress<double>(value => Progress = value);
    }

    #region Champs


    private readonly Lock ConsoleLock = new();
    private readonly StringBuilder ConsoleHistory = new();
    public double HistoryVerticalOffset;
    private readonly IServiceProvider ServiceProvider;
    private readonly GlobalOptionsViewModel GlobalOptions;
    private readonly IFFMpegService FFMpegService;
    private readonly IContentDialogService DialogService;
    private readonly Lock CancellationLock = new();
    private CancellationTokenSource? Cancellation;
    private TaskCompletionSource? Completion;

    #endregion

    #region Propriétés

    public DownloadOptionsViewModel Options { get; }

    #endregion

    #region Propriétés observables

    [ObservableProperty]
    public partial string Url { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FileName))]
    public partial string OutputPath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial double Progress { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedTime))]
    public partial TimeSpan CurrentTime { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedTime))]
    public partial TimeSpan TotalTime { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedTotalBytes))]
    public partial long TotalBytes { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPending))]
    [NotifyPropertyChangedFor(nameof(IsNotPending))]
    [NotifyCanExecuteChangedFor(nameof(StartDownloadCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelDownloadCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResetDownloadCommand))]
    [NotifyCanExecuteChangedFor(nameof(ChangeOutputDirectoryCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteDownloadCommand))]
    public partial DownloadStatus Status { get; set; } = DownloadStatus.Pending;

    #endregion

    #region Propriétés calculées

    public string FormattedTime => $"{CurrentTime:hh\\:mm\\:ss} / {TotalTime:hh\\:mm\\:ss}";

    public string FormattedTotalBytes => TotalBytes > 0
        ? ByteHelper.GetBytesReadable(TotalBytes)
        : "N/A";

    public string FileName => Path.GetFileName(OutputPath);

    public bool IsPending => Status is DownloadStatus.Pending;

    public bool IsNotPending => !IsPending;

    public bool IsCancelling => Status is DownloadStatus.Cancelling;

    public bool IsProcessing => Status is DownloadStatus.Analyzing
                                       or DownloadStatus.Downloading;

    public bool IsNotProcessing => !IsProcessing;

    public bool IsProcessed => Status is DownloadStatus.Completed
                                      or DownloadStatus.Cancelled
                                      or DownloadStatus.Failed;

    IDownloadOptions IDownloadRequest.Options => Options;

    #endregion

    #region Notifieurs

    public IProgress<double> PercentageNotifier { get; }

    public IProgress<TimeSpan> CurrentTimeNotifier { get; }

    #endregion

    #region Événements

    /// <summary>
    /// Événement déclenché lorsque le téléchargement démarre.
    /// </summary>
    public event Action? DownloadStarted;

    /// <summary>
    /// Événement déclenché lorsque le téléchargement se termine (avec succès ou pas).
    /// </summary>
    public event Action? DownloadCompleted;

    /// <summary>
    /// Événement déclenché lorsqu'une nouvelle ligne a été ajouté dans la console.
    /// </summary>
    public event Action<string>? ConsoleNewLine;

    /// <summary>
    /// Événement déclenché lorsque la console est vidée.
    /// </summary>
    public event Action? ConsoleCleared;

    /// <summary>
    /// Événement déclenché lorsque le téléchargement a demandé à être supprimé.
    /// </summary>
    public event Action? Disposing;

    /// <summary>
    /// Événement déclenché lorsque le statut du téléchargement a changé.
    /// </summary>
    public event Action<DownloadStatus>? StatusChanged;

    /// <summary>
    /// Événement déclenché lorsque la validité des critères d'ajout à la file peut avoir changé.
    /// </summary>
    public event Action? CanAddToQueueChanged;

    #endregion

    #region Gestion des événements

    /// <summary>
    /// Signale que le statut a changé.
    /// </summary>
    /// <param name="value">Le nouveau statut.</param>
    partial void OnStatusChanged(DownloadStatus value)
    {
        StatusChanged?.Invoke(value);
    }

    /// <summary>
    /// Signale que l'URL a changé.
    /// </summary>
    /// <param name="value">La nouvelle valeur.</param>
    partial void OnUrlChanged(string value)
    {
        CanAddToQueueChanged?.Invoke();
    }

    /// <summary>
    /// Signale que le chemin de destination a changé.
    /// </summary>
    /// <param name="value">La nouvelle valeur.</param>
    partial void OnOutputPathChanged(string value)
    {
        if (GlobalOptions.SetTitleWithFileName)
            Options.Title = Path.GetFileNameWithoutExtension(value);
        CanAddToQueueChanged?.Invoke();
    }

    #endregion

    #region Commandes

    /// <summary>
    /// Affiche la boîte de dialogue des options du téléchargement.
    /// </summary>
    [RelayCommand]
    private async Task OpenDownloadOptions()
    {
        DownloadOptionsDialog dialog = ServiceProvider.GetRequiredService<DownloadOptionsDialog>();
        await DialogService.ShowAsync(dialog, CancellationToken.None);
    }

    /// <summary>
    /// Analyse puis télécharge en mettant à jour l'état et la console.
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsPending))]
    public async Task StartDownload()
    {
        if (IsProcessing)
            return;

        CancellationTokenSource cancellation = new();
        CancellationToken cancellationToken = cancellation.Token;
        TaskCompletionSource completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            Cancellation = cancellation;
            Completion = completion;
            Status = DownloadStatus.Analyzing;
            Progress = 0;
            CurrentTime = TimeSpan.Zero;
            TotalTime = TimeSpan.Zero;
            TotalBytes = 0;
            ClearConsole();
            DownloadStarted?.Invoke();

            IMediaAnalysis analysis = await FFMpegService.AnalyseAsync(this, cancellationToken);

            if (long.TryParse(analysis.Raw.Format.Size, out long size))
                TotalBytes = size;
            TotalTime = analysis.Duration;
            Status = DownloadStatus.Downloading;

            bool success = await FFMpegService.DownloadAsync(analysis,
                                                             this,
                                                             ReportConsole,
                                                             CurrentTimeNotifier,
                                                             PercentageNotifier,
                                                             cancellationToken);

            if (success)
            {
                Status = DownloadStatus.Completed;
                if (GlobalOptions.AutoRemoveCompletedDownloads)
                    Dispose();
            }
            else if (cancellationToken.IsCancellationRequested)
                Status = DownloadStatus.Cancelled;
            else
                Status = DownloadStatus.Failed;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Status = DownloadStatus.Cancelled;
        }
        catch (Exception ex)
        {
            Status = DownloadStatus.Failed;
            ReportConsole(ex.Message);
        }
        finally
        {
            lock (CancellationLock)
                Cancellation = null;

            cancellation.Dispose();

            Completion = null;
            completion.TrySetResult();

            DownloadCompleted?.Invoke();
        }
    }

    private bool CanCancelDownload() => IsProcessing && !IsCancelling;

    /// <summary>
    /// Annule le téléchargement.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanCancelDownload))]
    public void CancelDownload()
    {
        lock (CancellationLock)
        {
            if (Cancellation is null)
                return;

            Status = DownloadStatus.Cancelling;
            Cancellation.Cancel();
        }
    }

    /// <summary>
    /// Définis le téléchargement comme en attente.
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsProcessed))]
    private void ResetDownload()
    {
        Status = DownloadStatus.Pending;
        Progress = 0;
        CurrentTime = TimeSpan.Zero;
        TotalTime = TimeSpan.Zero;
        TotalBytes = 0;
        ClearConsole();
    }

    /// <summary>
    /// Ouvre le dossier de destination du téléchargement.
    /// </summary>
    [RelayCommand]
    private void OpenOutputDirectory()
    {
        string? directory = Path.GetDirectoryName(OutputPath);

        if (!Directory.Exists(directory))
            return;

        ProcessStartInfo processInfo = new(directory)
        {
            UseShellExecute = true
        };

        Process.Start(processInfo);
    }

    /// <summary>
    /// Ouvre la fenêtre pour changer le dossier de destination du téléchargement.
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsPending))]
    private void ChangeOutputDirectory()
    {
        SaveFileDialog dialog = OutputFileDialogFactory.Create(OutputPath, Url);

        if (dialog.ShowDialog() is DialogResult.OK)
            OutputPath = dialog.FileName;
    }

    private bool CanDeleteDownload() => IsPending || IsProcessed;

    /// <summary>
    /// Ouvre la popin pour confirmer la suppression du téléchargement.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanDeleteDownload))]
    private async Task DeleteDownload()
    {
        DeleteDownloadDialog dialog = ServiceProvider.GetRequiredService<DeleteDownloadDialog>();

        ContentDialogResult result = await DialogService.ShowAsync(dialog, CancellationToken.None);

        if (result is ContentDialogResult.Primary)
            Dispose();
    }

    #endregion

    #region Méthodes

    /// <summary>
    /// Ajoute un message à l'historique de la console et notifie l'écouteur actuel.
    /// </summary>
    /// <param name="message">Le message à ajouter et à signaler.</param>
    public void ReportConsole(string message)
    {
        string line = message + Environment.NewLine;

        lock (ConsoleLock)
        {
            // Conserve le message dans l'historique.
            ConsoleHistory.Append(line);

            // Notifie le listener actuel.
            // L'appel est effectué sous verrou pour empêcher
            // un désabonnement simultané.
            ConsoleNewLine?.Invoke(line);
        }
    }

    /// <summary>
    /// Abonne un écouteur aux nouveaux messages.
    /// </summary>
    /// <param name="onNewLine">L'écouteur qui se déclenchera à l'ajout d'une nouvelle ligne.</param>
    /// <param name="onCleared">L'écouteur qui se déclenchera lorque la console sera vidée.</param>
    /// <returns>L'historique existant.</returns>
    public string SubscribeConsole(Action<string> onNewLine, Action onCleared)
    {
        lock (ConsoleLock)
        {
            ConsoleNewLine = onNewLine;
            ConsoleCleared = onCleared;
            return ConsoleHistory.ToString();
        }
    }

    /// <summary>
    /// Retire l'écouteur actuellement abonné à la console.
    /// </summary>
    public void UnsubscribeConsole()
    {
        lock (ConsoleLock)
        {
            ConsoleNewLine = null;
            ConsoleCleared = null;
        }
    }
    /// <summary>
    /// Renvoie l'historique complet de la console.
    /// </summary>
    /// <returns>L'historique complet de la console.</returns>
    public string GetConsole()
    {
        lock (ConsoleLock)
        {
            return ConsoleHistory.ToString();
        }
    }

    /// <summary>
    /// Efface l'historique des messages de la console.
    /// </summary>
    public void ClearConsole()
    {
        lock (ConsoleLock)
        {
            ConsoleHistory.Clear();
            ConsoleCleared?.Invoke();
        }
    }

    /// <summary>
    /// Attend la fin du téléchargement.
    /// </summary>
    /// <param name="cancellationToken">Un jeton d'annulation permettant d'arrêter d'attendre la fin du téléchargement.</param>
    public async Task WaitForCompletion(CancellationToken cancellationToken = default)
    {
        if (Completion is not null)
            await Completion.Task.WaitAsync(cancellationToken);
    }

    public void FromModel(DownloadItem item)
    {
        Url = item.Url;
        OutputPath = item.OutputPath;
        Progress = item.Progress;
        CurrentTime = item.CurrentTime;
        TotalTime = item.TotalTime;
        TotalBytes = item.TotalBytes;
        Status = item.Status;
        Options.FromModel(item.Options);
    }

    public DownloadItem ToModel() => new(
        Url,
        OutputPath,
        Progress,
        CurrentTime,
        TotalTime,
        TotalBytes,
        Status,
        Options.ToModel()
    );

    public void Dispose()
    {
        Disposing?.Invoke();
    }

    #endregion

}
