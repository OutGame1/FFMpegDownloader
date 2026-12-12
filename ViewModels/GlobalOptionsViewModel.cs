using CommunityToolkit.Mvvm.ComponentModel;

namespace FFMpegDownloader.ViewModels;

public sealed partial class GlobalOptionsViewModel : ObservableObject
{

    #region Options des téléchargements

    [ObservableProperty]
    public partial bool SetTitleWithFileName { get; set; }

    #endregion

    #region Options de la console

    [ObservableProperty]
    public partial bool WrapFFMpegConsole { get; set; }

    #endregion

}
