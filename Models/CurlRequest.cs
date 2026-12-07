namespace FFMpegDownloader.Models;

/// <summary>
/// Contient l'URL et les en-têtes extraits d'une commande cURL.
/// </summary>
public sealed class CurlRequest(string url)
{
    public readonly string Url = url;

    public readonly Dictionary<string, string> Headers = [];
}
