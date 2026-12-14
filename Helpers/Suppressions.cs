namespace FFMpegDownloader.Helpers;

public static class Suppressions
{

    #region ObservableProperty

    public const string ObservablePropertyCategory =
        "CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator";

    public const string ObservablePropertyCheckId =
        "MVVMTK0042:Prefer using [ObservableProperty] on partial properties";

    #endregion

}
