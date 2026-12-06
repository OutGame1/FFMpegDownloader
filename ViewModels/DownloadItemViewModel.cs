using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFMpegDownloader.Dialogs;
using FFMpegDownloader.Enums;
using FFMpegDownloader.Factories;
using FFMpegDownloader.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace FFMpegDownloader.ViewModels;

public sealed partial class DownloadItemViewModel : ObservableObject, IDownloadItem, IDisposable
{

    public DownloadItemViewModel(IServiceScopeFactory scopeFactory,
                                 MainViewModel mainViewModel,
                                 IContentDialogService dialogService)
    {
        Scope = scopeFactory.CreateScope();

        MainViewModel = mainViewModel;
        DialogService = dialogService;

        Options = Scope.ServiceProvider.GetRequiredService<DownloadOptionsViewModel>();

        CurrentTimeNotifier = new Progress<TimeSpan>(value => CurrentTime = value);
        ProgressNotifier = new Progress<double>(value => Progress = value);
    }

    #region Champs

    private readonly Lock ConsoleLock = new();
    private readonly StringBuilder ConsoleHistory = new();
    public double HistoryVerticalOffset;
    private readonly MainViewModel MainViewModel;
    private readonly IContentDialogService DialogService;
    private readonly IServiceScope Scope;

    #endregion

    #region Propriétés

    public IDownloadOptions Options { get; }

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
    [NotifyCanExecuteChangedFor(nameof(ChangeOutputDirectoryCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    public partial DownloadStatus Status { get; set; } = DownloadStatus.Pending;

    #endregion

    #region Propriétés calculées

    public string FormattedTime => $"{CurrentTime:hh\\:mm\\:ss} / {TotalTime:hh\\:mm\\:ss}";

    public string FileName => Path.GetFileName(OutputPath) ?? string.Empty;

    #endregion

    #region Notifieurs

    public IProgress<double> ProgressNotifier { get; }

    public IProgress<TimeSpan> CurrentTimeNotifier { get; }

    #endregion

    #region Événements

    public event Action<string>? ConsoleNewLine;

    #endregion

    #region Commandes

    private bool CanMoveUp() => MainViewModel.Downloads.Count > 1
                             && MainViewModel.Downloads.First() != this;

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp()
    {
        int index = MainViewModel.Downloads.IndexOf(this);

        MainViewModel.Downloads.Move(index, index - 1);

        if (index == 1)
            MainViewModel.Downloads[0].MoveUpCommand.NotifyCanExecuteChanged();

        if (index == MainViewModel.Downloads.Count - 1)
            MainViewModel.Downloads[^1].MoveDownCommand.NotifyCanExecuteChanged();
    }

    private bool CanMoveDown() => MainViewModel.Downloads.Count > 1
                               && MainViewModel.Downloads.Last() != this;

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown()
    {
        int index = MainViewModel.Downloads.IndexOf(this);

        MainViewModel.Downloads.Move(index, index + 1);

        if (index == 0)
            MainViewModel.Downloads[0].MoveUpCommand.NotifyCanExecuteChanged();

        if (index == MainViewModel.Downloads.Count - 2)
            MainViewModel.Downloads[^1].MoveDownCommand.NotifyCanExecuteChanged();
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

        if (result != ContentDialogResult.Primary)
            return;

        bool wasFirst = MainViewModel.Downloads.FirstOrDefault() == this;
        bool wasLast = MainViewModel.Downloads.LastOrDefault() == this;
        bool removed = MainViewModel.Downloads.Remove(this);

        if (removed && MainViewModel.Downloads.Count > 0)
        {
            if (wasFirst)
                // Le nouvel élément en tête ne peut plus monter.
                MainViewModel.Downloads[0].MoveUpCommand.NotifyCanExecuteChanged();
            else if (wasLast)
                // Le nouvel élément en fin de liste ne peut plus descendre.
                MainViewModel.Downloads[^1].MoveDownCommand.NotifyCanExecuteChanged();
        }

        Dispose(); // Ne pas oublier de dispose pour libérer le scope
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

    public void Dispose()
    {
        Scope.Dispose();
    }

    #endregion

}
