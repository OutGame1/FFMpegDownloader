using FFMpegDownloader.ViewModels;
using Wpf.Ui.Controls;

namespace FFMpegDownloader.Dialogs;

public partial class DeleteDownloadDialog : ContentDialog
{
    public DeleteDownloadDialog(DownloadItemViewModel download)
    {
        InitializeComponent();
        DataContext = download;
    }
}
