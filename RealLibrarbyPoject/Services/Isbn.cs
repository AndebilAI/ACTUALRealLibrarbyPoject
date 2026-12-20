namespace RealLibrarbyPoject.Services;

public enum IsbnProblem { None, Empty, BadFormat, BadCheckDigit }

public static class Isbn
{
    public static bool TryParse(string? input, out string isbn, out string isbn13) =>
        Check(input, out isbn, out isbn13) == IsbnProblem.None;

    /// <summary>
    /// Removes spaces, line breaks, hyphens and typographic dashes (typed or pasted input), then checks the
    /// length, the characters and the check digit of an ISBN-10 or ISBN-13. Lowercase x is accepted.
    /// </summary>
    public static IsbnProblem Check(string? input, out string isbn, out string isbn13)
    {
        isbn = new string((input ?? "").Where(c => !IsSeparator(c)).ToArray()).ToUpperInvariant();
        isbn13 = "";

        if (isbn.Length == 0) return IsbnProblem.Empty;

        if (isbn.Length == 10 && isbn[..9].All(char.IsAsciiDigit) && (char.IsAsciiDigit(isbn[9]) || isbn[9] == 'X'))
        {
            var sum = isbn.Select((c, i) => (c == 'X' ? 10 : c - '0') * (10 - i)).Sum();
            if (sum % 11 != 0) return IsbnProblem.BadCheckDigit;

            var body = "978" + isbn[..9];
            isbn13 = body + (10 - WeightedSum(body) % 10) % 10;
            return IsbnProblem.None;
        }

        if (isbn.Length == 13 && isbn.All(char.IsAsciiDigit) && (isbn.StartsWith("978") || isbn.StartsWith("979")))
        {
            if (WeightedSum(isbn) % 10 != 0) return IsbnProblem.BadCheckDigit;

            isbn13 = isbn;
            return IsbnProblem.None;
        }

        return IsbnProblem.BadFormat;
    }

    private static bool IsSeparator(char c) =>
        char.IsWhiteSpace(c) || c == '-' || (c >= '\u2010' && c <= '\u2015') || c == '\u2212';

    private static int WeightedSum(string digits) =>
        digits.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum();
}
