namespace RealLibrarbyPoject.Services;

public static class Isbn
{
    /// <summary>Removes spaces and hyphens and verifies the check digit of an ISBN-10 or ISBN-13.</summary>
    public static bool TryParse(string? input, out string isbn, out string isbn13)
    {
        isbn = new string((input ?? "").Where(c => c != '-' && !char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();
        isbn13 = "";

        if (isbn.Length == 10 && isbn[..9].All(char.IsAsciiDigit) && (char.IsAsciiDigit(isbn[9]) || isbn[9] == 'X'))
        {
            var sum = isbn.Select((c, i) => (c == 'X' ? 10 : c - '0') * (10 - i)).Sum();
            if (sum % 11 != 0) return false;

            var body = "978" + isbn[..9];
            isbn13 = body + (10 - WeightedSum(body) % 10) % 10;
            return true;
        }

        if (isbn.Length == 13 && isbn.All(char.IsAsciiDigit)
            && (isbn.StartsWith("978") || isbn.StartsWith("979"))
            && WeightedSum(isbn) % 10 == 0)
        {
            isbn13 = isbn;
            return true;
        }

        return false;
    }

    private static int WeightedSum(string digits) =>
        digits.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum();
}
