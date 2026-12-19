using CommunityToolkit.Mvvm.ComponentModel;
using static FFMpegDownloader.SettingsManager;

namespace FFMpegDownloader.ViewModels;

public sealed partial class GlobalOptionsViewModel : ObservableObject
{

    public GlobalOptionsViewModel()
    {
        Saving += SaveSettings;
    }

    #region Propiétés observables

    [ObservableProperty]
    public partial bool SetTitleWithFileName { get; set; } = Settings.SetTitleWithFileName;

    [ObservableProperty]
    public partial bool AutoPasteCurlCommand { get; set; } = Settings.AutoPasteCurlCommand;

    [ObservableProperty]
    public partial bool AutoRemoveCompletedDownloads { get; set; } = Settings.AutoRemoveCompletedDownloads;

    [ObservableProperty]
    public partial bool WrapFFMpegConsole { get; set; } = Settings.WrapFFMpegConsole;

    #endregion

    #region Méthodes

    private void SaveSettings()
    {
        Settings.SetTitleWithFileName = SetTitleWithFileName;
        Settings.AutoPasteCurlCommand = AutoPasteCurlCommand;
        Settings.AutoRemoveCompletedDownloads = AutoRemoveCompletedDownloads;
        Settings.WrapFFMpegConsole = WrapFFMpegConsole;
    }

    #endregion

}
