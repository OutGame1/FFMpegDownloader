using FFMpegDownloader.ViewModels;
using Wpf.Ui.Controls;

namespace FFMpegDownloader.Dialogs;

public partial class DownloadOptionsDialog : ContentDialog
{
    public DownloadOptionsDialog(DownloadItemViewModel downloadItemViewModel)
    {
        InitializeComponent();
        DataContext = downloadItemViewModel;
    }
}
