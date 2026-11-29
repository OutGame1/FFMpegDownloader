using FFMpegDownloader.Dialogs;
using FFMpegDownloader.Interfaces;
using FFMpegDownloader.ViewModels;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace FFMpegDownloader.Windows;

public sealed partial class MainWindow : FluentWindow
{

    public MainWindow(MainViewModel mainViewModel,
                      IFFMpegService ffmpegService,
                      IContentDialogService dialogService)
    {
        InitializeComponent();

        MainViewModel = mainViewModel;
        FFMpegService = ffmpegService;
        DialogService = dialogService;

        // Pour masquer le curseur dans la console, on définit la couleur du caret sur Transparent.
        FFMpegConsole.TextArea.Caret.CaretBrush = Brushes.Transparent;
        FFMpegConsole.Document.UndoStack.SizeLimit = 0;

        MainViewModel.SelectedDownloadChanged += OnSelectedDownloadChange;

        DataContext = MainViewModel;
        DialogService.SetDialogHost(RootContentDialogHost);
        Closing += OnClosing;
    }

    protected override async void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        bool installed = await FFMpegService.IsFFMpegInstalled();
        if (installed)
            return;

        ContentDialog dialog = new AskToInstallFFMpegDialog();
        ContentDialogResult result = await DialogService.ShowAsync(dialog, CancellationToken.None);
        if (result != ContentDialogResult.Primary)
        {
            Close();
            return;
        }

        CancellationTokenSource cancellationSource = new();

        dialog = new FFMpegInstallingDialog(cancellationSource);
        _ = DialogService.ShowAsync(dialog, CancellationToken.None);

        installed = await FFMpegService.InstallAsync(cancellationSource.Token);
        if (installed)
        {
            dialog = new FFMpegInstalledDialog();
            await DialogService.ShowAsync(dialog, CancellationToken.None);
            return;
        }

        if (cancellationSource.IsCancellationRequested)
            dialog = new FFMpegInstallationCancelledDialog();
        else
            dialog = new FFMpegInstallationFailedDialog();

        await DialogService.ShowAsync(dialog, CancellationToken.None);

        Close();
    }

    #region Champs

    private readonly MainViewModel MainViewModel;
    private readonly IFFMpegService FFMpegService;
    private readonly IContentDialogService DialogService;

    #endregion

    #region Propriétés calculées

    private bool IsFFMpegConsoleScrolledToEnd =>
        FFMpegConsole.VerticalOffset >= FFMpegConsole.ExtentHeight - FFMpegConsole.ViewportHeight - 1;

    private bool IsFFMpegConsoleSelectionActive =>
        FFMpegConsole.SelectionLength > 0;

    private bool IsFFMpegConsoleCollapsed => FFMpegConsole.ActualWidth == 0;

    #endregion

    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!MainViewModel.IsQueueRunning)
            return;

        e.Cancel = true;

        Closing -= OnClosing;

        try
        {
            await MainViewModel.StopQueueAsync();
        }
        finally
        {
            await Dispatcher.InvokeAsync(Close);
        }
    }

    private void OnConsoleTextReceived(string message)
    {
        Dispatcher.BeginInvoke(() =>
        {
            bool scrollToEnd = !IsFFMpegConsoleSelectionActive && IsFFMpegConsoleScrolledToEnd;

            FFMpegConsole.AppendText(message);

            if (scrollToEnd)
                FFMpegConsole.ScrollToEnd(); // Fait défiler automatiquement vers le bas si l'utilisateur est déjà en bas du TextBox
        });
    }

    private void OnSelectedDownloadChange(DownloadItemViewModel? oldDownload, DownloadItemViewModel? newDownload)
    {
        if (oldDownload is not null)
        {
            oldDownload.UnsubscribeConsole();
            oldDownload.HistoryVerticalOffset = FFMpegConsole.VerticalOffset;
        }

        if (newDownload is null)
        {
            FFMpegConsole.Clear();
            return;
        }

        FFMpegConsole.Text = newDownload.SubscribeConsole(OnConsoleTextReceived);
        if (newDownload.IsDownloading)
            FFMpegConsole.ScrollToEnd();
        else
            FFMpegConsole.ScrollToVerticalOffset(newDownload.HistoryVerticalOffset);
    }

    private void OnScrollConsoleToEndClick(object sender, RoutedEventArgs e)
    {
        FFMpegConsole.ScrollToEnd();
    }

    private void OnConsoleSplitterPreviewMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
            return;

        e.Handled = true;

        ConsoleColumn.Width = new GridLength(IsFFMpegConsoleCollapsed ? ActualWidth / 3 : 0);
    }

    private void OnFFMpegConsoleScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        MainViewModel.IsScrollConsoleToEndButtonVisible = !IsFFMpegConsoleScrolledToEnd;
    }
}
