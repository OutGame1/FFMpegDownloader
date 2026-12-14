using FFMpegDownloader.ViewModels;
using Wpf.Ui.Controls;

namespace FFMpegDownloader.Dialogs;

public sealed partial class DownloadOptionsDialog : ContentDialog
{
    public DownloadOptionsDialog(DownloadItemViewModel downloadItemViewModel)
    {
        InitializeComponent();
        DataContext = downloadItemViewModel;
    }
}
