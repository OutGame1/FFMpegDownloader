using System.Text;

namespace FFMpegDownloader.Helpers;

public static class StringHelper
{

    #region Constantes

    public const string CrLf = "\r\n";
    public const char Antislash = '\\';
    public const char DblQuote = '"';
    public const char Space = ' ';
    public const string IfModifiedSinceHeader = "if-modified-since";
    public const string IfNoneMatchHeader = "if-none-match";
    public const string CacheControlHeader = "cache-control";
    public const string PragmaHeader = "pragma";
    public const string NoCacheHeaderValue = "no-cache";
    public const string TitleMetadataKey = "title";
    public const string ArtistMetadataKey = "artist";
    public const string AlbumMetadataKey = "album";
    public const string DateMetadataKey = "date";
    public const string GenreMetadataKey = "genre";
    public const string CommentMetadataKey = "comment";

    #endregion

    public static string QuoteArgument(string value)
    {
        StringBuilder result = new(DblQuote.ToString());
        int backslashes = 0;

        foreach (char c in value)
        {
            switch (c)
            {
                case Antislash:
                    backslashes++;
                    break;

                case DblQuote:
                    result.Append(Antislash, backslashes * 2 + 1)
                          .Append(DblQuote);
                    backslashes = 0;
                    break;

                default:
                    result.Append(Antislash, backslashes)
                          .Append(c);
                    backslashes = 0;
                    break;
            }
        }

        result.Append(Antislash, backslashes * 2)
              .Append(DblQuote);

        return result.ToString();
    }
}
