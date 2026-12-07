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
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    public partial DownloadStatus Status { get; set; } = DownloadStatus.Pending;

    #endregion

    #region Propriétés calculées

    public string FormattedTime => $"{CurrentTime:hh\\:mm\\:ss} / {TotalTime:hh\\:mm\\:ss}";

    public string FileName => Path.GetFileName(OutputPath) ?? string.Empty;

    public bool IsPending => Status == DownloadStatus.Pending;

    public bool IsNotPending => Status != DownloadStatus.Pending;

    IDownloadOptions IDownloadItem.Options => Options;

    #endregion

    #region Notifieurs

    public IProgress<double> ProgressNotifier { get; }

    public IProgress<TimeSpan> CurrentTimeNotifier { get; }

    #endregion

    #region Événements

    public event Action<string>? ConsoleNewLine;

    public event Action? DeleteRequested;

    public event Action? CanAddToQueueChanged;

    partial void OnUrlChanged(string value)
    {
        CanAddToQueueChanged?.Invoke();
    }

    partial void OnOutputPathChanged(string value)
    {
        CanAddToQueueChanged?.Invoke();
    }

    #endregion

    #region Commandes

    [RelayCommand]
    private async Task OpenDownloadOptions()
    {
        DownloadOptionsDialog dialog = new(this);
        await DialogService.ShowAsync(dialog, CancellationToken.None);
    }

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

    private bool CanChangeOutputDirectory() =>
        Status == DownloadStatus.Pending;

    [RelayCommand(CanExecute = nameof(CanChangeOutputDirectory))]
    private void ChangeOutputDirectory()
    {
        SaveFileDialog dialog = OutputFileDialogFactory.Create(OutputPath, Url);

        if (dialog.ShowDialog() == DialogResult.OK)
            OutputPath = dialog.FileName;
    }

    private bool CanDeleteDownload() =>
        Status != DownloadStatus.Downloading &&
        Status != DownloadStatus.Analyzing;

    [RelayCommand(CanExecute = nameof(CanDeleteDownload))]
    private async Task Delete()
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

}
