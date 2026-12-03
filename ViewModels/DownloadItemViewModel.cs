using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFMpegDownloader.Dialogs;
using FFMpegDownloader.Enums;
using FFMpegDownloader.Interfaces;
using FFMpegDownloader.Models;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace FFMpegDownloader.ViewModels;

public sealed partial class DownloadItemViewModel : ObservableObject, IDownloadRequest
{

    public DownloadItemViewModel(MainViewModel mainViewModel,
                                 AdvancedOptionsViewModel advancedOptionsViewModel,
                                 IContentDialogService dialogService)
    {
        Downloads = mainViewModel.Downloads;
        DialogService = dialogService;

        Url = new(mainViewModel.VideoUrl);
        OutputPath = mainViewModel.OutputPath;
        Options = advancedOptionsViewModel.CreateSnapshot();

        CurrentTimeNotifier = new Progress<TimeSpan>(value => CurrentTime = value);
        ProgressNotifier = new Progress<double>(value => Progress = value);
    }

    #region Champs

    private readonly Lock ConsoleLock = new();
    private readonly StringBuilder ConsoleHistory = new();
    public double HistoryVerticalOffset;
    private readonly ObservableCollection<DownloadItemViewModel> Downloads;
    private readonly IContentDialogService DialogService;

    #endregion

    #region Propriétés

    public DownloadOptions Options { get; }

    #endregion

    #region Propriétés observables

    [ObservableProperty]
    public partial Uri Url { get; set; }

    [ObservableProperty]
    public partial string OutputPath { get; set; }

    [ObservableProperty]
    public partial double Progress { get; set; } = 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedTime))]
    public partial TimeSpan CurrentTime { get; set; } = TimeSpan.Zero;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedTime))]
    public partial TimeSpan TotalTime { get; set; } = TimeSpan.Zero;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusMessage))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    public partial DownloadStatus Status { get; set; } = DownloadStatus.Pending;

    #endregion

    #region Propriétés calculées

    public string FormattedTime => $"{CurrentTime:hh\\:mm\\:ss} / {TotalTime:hh\\:mm\\:ss}";

    public string FileName => Path.GetFileName(OutputPath);

    public string StatusMessage => Status switch
    {
        DownloadStatus.Pending => "En attente",
        DownloadStatus.Downloading => "Téléchargement",
        DownloadStatus.Analyzing => "Analyse",
        DownloadStatus.Completed => "Terminé",
        DownloadStatus.Paused => "En pause",
        DownloadStatus.Failed => "Échec",
        _ => "Inconnu"
    };

    #endregion

    #region Notifieurs

    public IProgress<double> ProgressNotifier { get; }

    public IProgress<TimeSpan> CurrentTimeNotifier { get; }

    #endregion

    #region Événements

    public event Action<string>? ConsoleNewLine;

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

    public string SubscribeConsole(Action<string> listener)
    {
        lock (ConsoleLock)
        {
            ConsoleNewLine = listener;
            return ConsoleHistory.ToString();
        }
    }

    public void UnsubscribeConsole()
    {
        lock (ConsoleLock)
        {
            ConsoleNewLine = null;
        }
    }

    public string GetConsole()
    {
        lock (ConsoleLock)
        {
            return ConsoleHistory.ToString();
        }
    }

    public void ClearConsole()
    {
        lock (ConsoleLock)
        {
            ConsoleHistory.Clear();
        }
    }

    #endregion

    #region Commandes

    private bool CanDeleteDownload() =>
        Status != DownloadStatus.Downloading &&
        Status != DownloadStatus.Analyzing;

    [RelayCommand(CanExecute = nameof(CanDeleteDownload))]
    private async Task Delete()
    {
        DeleteDownloadDialog dialog = new(this);

        ContentDialogResult result = await DialogService.ShowAsync(dialog, CancellationToken.None);

        if (result == ContentDialogResult.Primary)
        {
            Downloads.Remove(this);
        }
    }

    #endregion

}
