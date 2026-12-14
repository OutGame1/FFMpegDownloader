using CommunityToolkit.Mvvm.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using static FFMpegDownloader.Helpers.Suppressions;
using static FFMpegDownloader.SettingsManager;

namespace FFMpegDownloader.ViewModels;

public sealed partial class GlobalOptionsViewModel : ObservableObject
{

    #region Propiétés observables

    [ObservableProperty]
    [SuppressMessage(
        ObservablePropertyCategory,
        ObservablePropertyCheckId,
        Justification = "Utilisation du champ pour initialiser le paramètre sans déclencher On...Changed.")]
    public bool setTitleWithFileName = Settings.SetTitleWithFileName;

    [ObservableProperty]
    [SuppressMessage(
        ObservablePropertyCategory,
        ObservablePropertyCheckId,
        Justification = "Utilisation du champ pour initialiser le paramètre sans déclencher On...Changed.")]
    public bool wrapFFMpegConsole = Settings.WrapFFMpegConsole;

    #endregion

    #region Événéments

    partial void OnSetTitleWithFileNameChanged(bool value)
    {
        Settings.SetTitleWithFileName = value;
    }

    partial void OnWrapFFMpegConsoleChanged(bool value)
    {
        Settings.WrapFFMpegConsole = value;
    }

    #endregion

}
