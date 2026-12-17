using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace FFMpegDownloader.Views;

/// <summary>
/// Représente la carte d'un téléchargement.
/// </summary>
public partial class DownloadItemView : UserControl
{

    public DownloadItemView()
    {
        InitializeComponent();
    }

    #region Gestion des événements

    private void OnDownloadMenuButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        ContextMenu contextMenu = button.ContextMenu;

        contextMenu.PlacementTarget = button;
        contextMenu.Placement = PlacementMode.Bottom;
        contextMenu.IsOpen = true;

        e.Handled = true;
    }

    #endregion

}
