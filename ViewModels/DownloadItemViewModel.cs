using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFMpegDownloader.Dialogs;
using FFMpegDownloader.Enums;
using FFMpegDownloader.Factories;
using FFMpegDownloader.Interfaces;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace FFMpegDownloader.ViewModels;

public sealed partial class DownloadItemViewModel : ObservableObject, IDownloadItem
{

    public DownloadItemViewModel(DownloadOptionsViewModel downloadOptionsViewModel,
                                 IContentDialogService dialogService)
    {
        DialogService = dialogService;
        Options = downloadOptionsViewModel;

        CurrentTimeNotifier = new Progress<TimeSpan>(value => CurrentTime = value);
        ProgressNotifier = new Progress<double>(value => Progress = value);
    }

    #region Champs

    private readonly Lock ConsoleLock = new();
    private readonly StringBuilder ConsoleHistory = new();
    public double HistoryVerticalOffset;
    private readonly IContentDialogService DialogService;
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
    public partial double Progress { get; set; } = 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedTime))]
    public partial TimeSpan CurrentTime { get; set; } = TimeSpan.Zero;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedTime))]
    public partial TimeSpan TotalTime { get; set; } = TimeSpan.Zero;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPending))]
    [NotifyPropertyChangedFor(nameof(IsNotPending))]
    [NotifyCanExecuteChangedFor(nameof(ChangeOutputDirectoryCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteDownloadCommand))]
    public partial DownloadStatus Status { get; set; } = DownloadStatus.Pending;

    #endregion

    #region Propriétés calculées

    public string FormattedTime => $"{CurrentTime:hh\\:mm\\:ss} / {TotalTime:hh\\:mm\\:ss}";

    public string FileName => Path.GetFileName(OutputPath) ?? string.Empty;

    public bool IsPending => Status == DownloadStatus.Pending;

    public bool IsNotPending => Status != DownloadStatus.Pending;

    public bool IsRunning => Completion is not null;

    IDownloadOptions IDownloadItem.Options => Options;

    #endregion

    #region Notifieurs

    public IProgress<double> ProgressNotifier { get; }

    public IProgress<TimeSpan> CurrentTimeNotifier { get; }

    #endregion

    #region Événements

    /// <summary>
    /// Événement déclenché lorsqu'une nouvelle ligne a été ajouté dans la console.
    /// </summary>
    public event Action<string>? ConsoleNewLine;

    /// <summary>
    /// Événement déclenché lorsque le téléchargement a demandé à être supprimé.
    /// </summary>
    public event Action? DeleteRequested;

    /// <summary>
    /// Événement déclenché lorsque la validité des critères d'ajout à la file peut avoir changé.
    /// </summary>
    public event Action? CanAddToQueueChanged;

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
        DownloadOptionsDialog dialog = new(this);
        await DialogService.ShowAsync(dialog, CancellationToken.None);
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
    /// Indique si on peut changer le dossier de destination du téléchargement.
    /// </summary>
    /// <returns>Un booléen indiquant si on peut changer le dossier de destination du téléchargement.</returns>
    private bool CanChangeOutputDirectory() =>
        Status == DownloadStatus.Pending;

    /// <summary>
    /// Ouvre la fenêtre pour changer le dossier de destination du téléchargement.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanChangeOutputDirectory))]
    private void ChangeOutputDirectory()
    {
        SaveFileDialog dialog = OutputFileDialogFactory.Create(OutputPath, Url);

        if (dialog.ShowDialog() == DialogResult.OK)
            OutputPath = dialog.FileName;
    }

    /// <summary>
    /// Indique si le téléchargement peut être supprimé.
    /// </summary>
    /// <returns>Un booléen indiquant si le téléchargement peut être supprimé.</returns>
    private bool CanDeleteDownload() =>
        Status != DownloadStatus.Downloading &&
        Status != DownloadStatus.Analyzing;

    /// <summary>
    /// Ouvre la popin pour confirmer la suppression du téléchargement.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanDeleteDownload))]
    private async Task DeleteDownload()
    {
        DeleteDownloadDialog dialog = new(this);

        ContentDialogResult result = await DialogService.ShowAsync(dialog, CancellationToken.None);

        if (result == ContentDialogResult.Primary)
            DeleteRequested?.Invoke();
    }

    #endregion

    #region Méthodes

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
    /// <param name="listener">L'écouteur à ajouter.</param>
    /// <returns>L'historique existant.</returns>
    public string SubscribeConsole(Action<string> listener)
    {
        lock (ConsoleLock)
        {
            ConsoleNewLine = listener;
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
        }
    }

    public CancellationToken Start()
    {
        Cancellation = new CancellationTokenSource();
        Completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        return Cancellation.Token;
    }

    public async Task Cancel()
    {
        Cancellation?.Cancel();
        await WaitForCompletion();
    }

    public async Task WaitForCompletion(CancellationToken cancellationToken = default)
    {
        if (Completion is not null)
            await Completion.Task.WaitAsync(cancellationToken);
    }

    public void Complete()
    {
        Cancellation?.Dispose();
        Cancellation = null;

        TaskCompletionSource? completion = Completion;
        Completion = null;

        completion?.TrySetResult();
    }

    #endregion

}
