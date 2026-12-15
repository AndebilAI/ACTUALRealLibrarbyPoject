namespace RealLibrarbyPoject.Models;

// Properties are nullable on purpose: BookService validates them and returns its own messages.
public class BookInput
{
    public string? Title { get; set; }
    public string? Author { get; set; }
    public string? Isbn { get; set; }
    public string? Genre { get; set; }
    public int? Year { get; set; }
}

public class AddBookInput : BookInput
{
    /// <summary>Answer to "increase the number of copies?": null = not asked yet, true = yes, false = no.</summary>
    public bool? IncreaseCopies { get; set; }
}

public record BookResponse(
    int Id, string Title, string Author, string Isbn, string? Genre, int? Year,
    int TotalCopies, int AvailableCopies);

public record BookQuery(string? Search = null, string? Author = null, string? Genre = null, int? Year = null);
