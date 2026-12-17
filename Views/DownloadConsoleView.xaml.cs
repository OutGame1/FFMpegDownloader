using FFMpegDownloader.Enums;
using FFMpegDownloader.ViewModels;
using ICSharpCode.AvalonEdit.Rendering;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FFMpegDownloader.Views;

/// <summary>
/// Représente la vue de la console de sortie de FFMpeg.
/// </summary>
public partial class DownloadConsoleView : UserControl
{

    public new MainViewModel DataContext
    {
        get => (MainViewModel)base.DataContext;
        set => base.DataContext = value;
    }

    public DownloadConsoleView()
    {
        InitializeComponent();

        // Pour masquer le curseur dans la console, on définit la couleur du caret sur Transparent.
        FFMpegConsole.TextArea.Caret.CaretBrush = Brushes.Transparent;
        FFMpegConsole.Document.UndoStack.SizeLimit = 0;
        FFMpegConsole.Options.EnableVirtualSpace = true;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    #region Propriétés calculées

    private bool IsFFMpegConsoleScrolledToEnd =>
        FFMpegConsole.VerticalOffset >= FFMpegConsole.ExtentHeight - FFMpegConsole.ViewportHeight - 1;

    private bool IsFFMpegConsoleSelectionActive =>
        FFMpegConsole.SelectionLength > 0;

    #endregion

    #region Gestion des événements

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        DataContext.SelectedDownloadChanged += OnSelectedDownloadChange;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        DataContext.SelectedDownloadChanged -= OnSelectedDownloadChange;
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
                ScrollConsoleToEnd(); // Fait défiler automatiquement vers le bas si l'utilisateur est déjà en bas du TextBox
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
                ScrollConsoleToEnd();
                break;
            default:
                FFMpegConsole.ScrollToVerticalOffset(newDownload.HistoryVerticalOffset);
                break;
        }
    }

    /// <summary>
    /// Fait défiler la console jusqu'à son dernier message.
    /// </summary>
    private void OnScrollConsoleToEndClick(object sender, RoutedEventArgs e) => ScrollConsoleToEnd();

    /// <summary>
    /// Actualise la visibilité du bouton de retour en bas de console.
    /// </summary>
    private void OnFFMpegConsoleScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        DataContext.IsScrollConsoleToEndButtonVisible = !IsFFMpegConsoleScrolledToEnd;
    }

    #endregion

    #region Méthodes

    /// <summary>
    /// Fait défiler la console jusqu'à la fin du document en alignant
    /// le bas de la dernière ligne avec le bas de la zone visible.
    /// </summary>
    /// <remarks>
    /// Contournement d'un problème de défilement d'AvalonEdit lorsque
    /// l'option <c>WordWrap</c> est activée.<br/>
    /// <br/>
    /// Dans cette situation, <see cref="TextEditor.ScrollToEnd"/> peut ne pas atteindre
    /// la véritable fin visuelle du document, car les lignes renvoyées
    /// automatiquement à la ligne ne sont pas correctement prises en compte.<br/>
    /// <br/>
    /// On utilise donc <see cref="TextEditor.ScrollTo"/> avec
    /// <see cref="VisualYPosition.LineBottom"/> et la hauteur de la zone
    /// visible comme référence. Cela permet d'aligner explicitement le bas
    /// de la dernière ligne avec le bas de la console.<br/>
    /// <br/>
    /// <a href="https://github.com/icsharpcode/AvalonEdit/issues/226">Le lien vers l'issue</a>
    /// </remarks>
    private void ScrollConsoleToEnd() => FFMpegConsole.ScrollTo(
        line: FFMpegConsole.LineCount,
        column: 0,
        yPositionMode: VisualYPosition.LineBottom,
        referencedVerticalViewPortOffset: FFMpegConsole.ViewportHeight,
        minimumScrollFraction: 0);

    #endregion

}
