namespace FFMpegDownloader.Helpers;

public static class ByteHelper
{

    #region Constantes

    private const long Kilobyte = 1L << 10;
    private const long Megabyte = 1L << 20;
    private const long Gigabyte = 1L << 30;
    private const long Terabyte = 1L << 40;
    private const long Petabyte = 1L << 50;
    private const long Exabyte = 1L << 60;

    #endregion

    /// <summary>
    /// Renvoie la taille d'un fichier donnée sous forme de valeur 64 bits dans un format lisible par un être humain.
    /// </summary>
    /// <param name="bytes">La taille du fichier à rendre lisible</param>
    /// <returns>La taille dans un format lisible par un être humain</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Si <paramref name="bytes"/> est négatif.
    /// </exception>
    public static string GetBytesReadable(long bytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bytes);

        double bytesAsDouble = bytes;

        return bytes switch
        {
            >= Exabyte => $"{bytesAsDouble / Exabyte:0.###} EB",
            >= Petabyte => $"{bytesAsDouble / Petabyte:0.###} PB",
            >= Terabyte => $"{bytesAsDouble / Terabyte:0.###} TB",
            >= Gigabyte => $"{bytesAsDouble / Gigabyte:0.###} GB",
            >= Megabyte => $"{bytesAsDouble / Megabyte:0.###} MB",
            >= Kilobyte => $"{bytesAsDouble / Kilobyte:0.###} KB",
            _ => bytes.ToString("0 B")
        };
    }

}
