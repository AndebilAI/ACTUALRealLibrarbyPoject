namespace RealLibrarbyPoject.Models;

public class Loan
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public string UserId { get; set; } = "";
    public DateTime BorrowedAt { get; set; }
    public DateTime? ReturnedAt { get; set; }

    /// <summary>When the book should be back. Null for loans made before due dates existed.</summary>
    public DateTime? DueAt { get; set; }
}

/// <summary>Active reservations of one book, oldest first, form its waiting list.</summary>
public class Reservation
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public string UserId { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; } = true;
}
