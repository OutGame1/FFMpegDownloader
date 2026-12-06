using FFMpegDownloader.ViewModels;
using System.Windows;
using Wpf.Ui.Controls;

namespace FFMpegDownloader.Windows;

public sealed partial class CurlImportWindow : FluentWindow
{
    private readonly CurlImportViewModel curlImportViewModel;

    public string CommandText => curlImportViewModel.CommandText;

    public CurlImportWindow(MainWindow mainWindow, 
                            CurlImportViewModel curlImportViewModel)
    {
        InitializeComponent();

        Owner = mainWindow;
        DataContext = curlImportViewModel;

        this.curlImportViewModel = curlImportViewModel;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = !string.IsNullOrWhiteSpace(curlImportViewModel.CommandText);
    }
}
