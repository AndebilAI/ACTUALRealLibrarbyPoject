namespace RealLibrarbyPoject.Models;

public class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";

    /// <summary>ISBN as entered, without spaces and hyphens (10 or 13 characters).</summary>
    public string Isbn { get; set; } = "";

    /// <summary>ISBN-13 form, so ISBN-10 and ISBN-13 of one edition count as the same book.</summary>
    public string IsbnKey { get; set; } = "";

    public string? Genre { get; set; }
    public int? Year { get; set; }
    public int TotalCopies { get; set; } = 1;

    /// <summary>Deleted books are only hidden, so their loan history survives.</summary>
    public bool IsDeleted { get; set; }
}
