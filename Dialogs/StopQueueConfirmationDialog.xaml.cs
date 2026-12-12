using Wpf.Ui.Controls;

namespace FFMpegDownloader.Dialogs;

public partial class StopQueueConfirmationDialog : ContentDialog
{

    public bool CancelCurrentDownload =>
        CancelCurrentDownloadCheckBox.IsChecked == true;

    public StopQueueConfirmationDialog()
    {
        InitializeComponent();
    }
}
