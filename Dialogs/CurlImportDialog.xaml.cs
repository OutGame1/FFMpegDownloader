using System.Windows;
using Wpf.Ui.Controls;

namespace FFMpegDownloader.Dialogs;

public sealed partial class CurlImportDialog : ContentDialog
{

    public CurlImportDialog()
    {
        InitializeComponent();

        if (Clipboard.ContainsText())
        {
            string text = Clipboard.GetText();
            if (text.StartsWith("curl", StringComparison.OrdinalIgnoreCase))
            {
                CommandTextBox.Text = text;
                CommandDetectedTextBlock.Visibility = Visibility.Visible;
            }
        }
    }

    public string CommandText => CommandTextBox.Text;

}
