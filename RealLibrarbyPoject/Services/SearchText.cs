using System.Globalization;
using System.Text;

namespace RealLibrarbyPoject.Services;

public static class SearchText
{
    /// <summary>
    /// Makes text comparable for searching: lowercase and without accents, so "Tavčar", "TAVČAR" and
    /// "tavcar" are the same. Never throws, whatever characters it is given.
    /// </summary>
    public static string Fold(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";

        string decomposed;
        try
        {
            decomposed = value.Normalize(NormalizationForm.FormD);
        }
        catch (Exception e) when (e is ArgumentException or PlatformNotSupportedException)
        {
            decomposed = value;   // e.g. a lone surrogate or no normalisation data on this system
        }

        var result = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed.ToLowerInvariant())
        {
            switch (c)
            {
                // Written out, so that Slovenian and Croatian letters work even without normalisation data
                case 'č' or 'ć': result.Append('c'); break;
                case 'š': result.Append('s'); break;
                case 'ž': result.Append('z'); break;
                case 'đ': result.Append('d'); break;
                default:
                    if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                        result.Append(c);
                    break;
            }
        }
        return result.ToString();
    }
}
