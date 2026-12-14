using FFMpegDownloader.ViewModels;
using Wpf.Ui.Controls;

namespace FFMpegDownloader.Dialogs;

public sealed partial class DeleteDownloadDialog : ContentDialog
{
    public DeleteDownloadDialog(DownloadItemViewModel download)
    {
        InitializeComponent();
        DataContext = download;
    }
}
