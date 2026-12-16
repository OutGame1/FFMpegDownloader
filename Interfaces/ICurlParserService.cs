using FFMpegDownloader.Models;

namespace FFMpegDownloader.Interfaces;

/// <summary>
/// Extrait l'URL et les en-têtes d'une commande cURL prise en charge.
/// </summary>
public interface ICurlParserService
{

    /// <summary>
    /// Analyse une commande cURL et renvoie son URL et ses en-têtes HTTP.
    /// </summary>
    /// <param name="command">La commande à analyser.</param>
    /// <returns>Un objet <see cref="CurlRequest"/> avec les informations de la commande.</returns>
    /// <exception cref="FormatException">Si l'URL est introuvable dans la commande cURL.</exception>
    CurlRequest Parse(string command);

}
