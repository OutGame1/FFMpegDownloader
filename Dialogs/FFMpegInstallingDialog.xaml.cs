using Wpf.Ui.Controls;

namespace FFMpegDownloader.Dialogs;

public sealed partial class FFMpegInstallingDialog : ContentDialog
{
    private readonly CancellationTokenSource CancellationSource;

    public FFMpegInstallingDialog(CancellationTokenSource cancellationSource)
    {
        InitializeComponent();

        CancellationSource = cancellationSource;

        ButtonClicked += OnCancellationRequested;
        Closing += OnClosing;
    }

    private void OnCancellationRequested(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        CloseButtonText = "Annulation en cours...";
        CancellationSource.Cancel();
        ButtonClicked -= OnCancellationRequested;
    }

    private void OnClosing(ContentDialog sender, ContentDialogClosingEventArgs args)
    {
        // Empêche la fermeture du dialogue par l'utilisateur.
        args.Cancel = true;
    }
}
