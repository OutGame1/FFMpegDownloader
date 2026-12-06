using FFMpegDownloader.Enums;
using FFMpegDownloader.ViewModels;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Wpf.Ui;
using Wpf.Ui.Controls;
using WpfButton = Wpf.Ui.Controls.Button;

namespace FFMpegDownloader.Windows;

public sealed partial class MainWindow : FluentWindow
{

    public MainWindow(MainViewModel mainViewModel,
                      IContentDialogService dialogService)
    {
        InitializeComponent();

        MainViewModel = mainViewModel;
        DialogService = dialogService;

        // Pour masquer le curseur dans la console, on définit la couleur du caret sur Transparent.
        FFMpegConsole.TextArea.Caret.CaretBrush = Brushes.Transparent;
        FFMpegConsole.Document.UndoStack.SizeLimit = 0;

        MainViewModel.SelectedDownloadChanged += OnSelectedDownloadChange;

        DataContext = MainViewModel;
        DialogService.SetDialogHost(RootContentDialogHost);
        Closing += OnClosing;
    }

    #region Champs

    private readonly MainViewModel MainViewModel;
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

        switch (newDownload.Status)
        {
            case DownloadStatus.Analyzing:
                // Ne fait rien, car l'analyse ne produit pas de sortie console.
                break;
            case DownloadStatus.Downloading:
                FFMpegConsole.ScrollToEnd();
                break;
            default:
                FFMpegConsole.ScrollToVerticalOffset(newDownload.HistoryVerticalOffset);
                break;
        }
    }

    private void OnScrollConsoleToEndClick(object sender, RoutedEventArgs e)
    {
        FFMpegConsole.ScrollToEnd();
    }

    private void OnConsoleSplitterPreviewMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
            return;

        e.Handled = true;

        if (IsFFMpegConsoleCollapsed)
        {
            MainColumn.Width = new GridLength(2, GridUnitType.Star);
            ConsoleColumn.Width = new GridLength(1, GridUnitType.Star);
        }
        else
        {
            ConsoleColumn.Width = new GridLength(0);
        }
    }

    private void OnFFMpegConsoleScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        MainViewModel.IsScrollConsoleToEndButtonVisible = !IsFFMpegConsoleScrolledToEnd;
    }

    private void OnDownloadMenuButtonPreviewMouseLeftButtonUp(object sender, RoutedEventArgs e)
    {
        if (sender is not WpfButton button || button.Tag is not Border card)
            return;

        // On s'assure que le DataContext du menu contextuel est le même que celui de la carte
        // car sinon quand on clique sur le bouton du menu contextuel sans avoir déjà déclenché
        // au moins une fois le menu contextuel avec clic droit, le DataContext est à null.
        card.ContextMenu.DataContext = card.DataContext;
        card.ContextMenu.IsOpen = true;
        e.Handled = true;
    }
}
