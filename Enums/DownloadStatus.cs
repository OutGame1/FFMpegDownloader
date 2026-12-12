namespace FFMpegDownloader.Enums;

/// <summary>
/// Représente les différents états d'un téléchargement.
/// </summary>
public enum DownloadStatus
{
    Pending,
    Downloading,
    Analyzing,
    Completed,
    Cancelled,
    Failed
}
