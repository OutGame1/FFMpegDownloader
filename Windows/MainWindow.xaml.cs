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
using static FFMpegDownloader.SettingsManager;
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

        // On définit une première fois les tailles existantes
        PreviousMainWidth = MainColumn.Width;
        PreviousConsoleWidth = ConsoleColumn.Width;

        // On applique la largeur de console sauvegardée dans les paramètres
        double consoleWidth = Settings.ConsoleWidth;
        MainColumn.Width = new GridLength(1 - consoleWidth, GridUnitType.Star);
        ConsoleColumn.Width = new GridLength(consoleWidth, GridUnitType.Star);

        MainViewModel.SelectedDownloadChanged += OnSelectedDownloadChange;

        DataContext = MainViewModel;
        DialogService.SetDialogHost(RootContentDialogHost);

        SettingsManager.Saving += SaveConsoleWidth;
        Closing += OnClosing;
    }

    #region Champs

    private readonly MainViewModel MainViewModel;
    private readonly IContentDialogService DialogService;
    private GridLength PreviousMainWidth;
    private GridLength PreviousConsoleWidth;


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
        e.Cancel = true;
        Closing -= OnClosing;

        try
        {
            await MainViewModel.DisposeAsync();
        }
        finally
        {
            await Dispatcher.InvokeAsync(Close);
        }
    }

    /// <summary>
    /// Ajoute à la console le message reçu du téléchargement sélectionné.
    /// </summary>
    /// <param name="message">Le message à ajouter à la console.</param>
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

    /// <summary>
    /// Met à jour la console lors du changement de téléchargement sélectionné.
    /// </summary>
    /// <param name="oldDownload">L'ancien téléchargement sélectionné.</param>
    /// <param name="newDownload">Le nouveau téléchargement sélectionné.</param>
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

        FFMpegConsole.Text = newDownload.SubscribeConsole(OnConsoleTextReceived,
                                                          FFMpegConsole.Clear);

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

    /// <summary>
    /// Fait défiler la console jusqu'à son dernier message.
    /// </summary>
    private void OnScrollConsoleToEndClick(object sender, RoutedEventArgs e)
    {
        FFMpegConsole.ScrollToEnd();
    }

    /// <summary>
    /// Réduit ou restaure la console au double-clic sur son séparateur.
    /// </summary>
    private void OnConsoleSplitterPreviewMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton is not MouseButton.Left)
            return;

        e.Handled = true;

        if (IsFFMpegConsoleCollapsed)
        {
            MainColumn.Width = PreviousMainWidth;
            ConsoleColumn.Width = PreviousConsoleWidth;
        }
        else
        {
            PreviousMainWidth = MainColumn.Width;
            PreviousConsoleWidth = ConsoleColumn.Width;

            ConsoleColumn.Width = new GridLength(0, GridUnitType.Star);
        }
    }

    /// <summary>
    /// Actualise la visibilité du bouton de retour en bas de console.
    /// </summary>
    private void OnFFMpegConsoleScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        MainViewModel.IsScrollConsoleToEndButtonVisible = !IsFFMpegConsoleScrolledToEnd;
    }

    /// <summary>
    /// Ouvre le menu contextuel associé au bouton d'un téléchargement.
    /// </summary>
    private void OnDownloadMenuButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender is not WpfButton button)
            return;

        ContextMenu contextMenu = button.ContextMenu;
        contextMenu.PlacementTarget = button;
        contextMenu.Placement = PlacementMode.Bottom;
        contextMenu.IsOpen = true;
        e.Handled = true;
    }

    private void SaveConsoleWidth()
    {
        // Calcule le ratio normalisé de la largeur de la console sur la somme des deux colonnes.
        double total = MainColumn.Width.Value + ConsoleColumn.Width.Value;
        Settings.ConsoleWidth = ConsoleColumn.Width.Value / total;
    }

}
