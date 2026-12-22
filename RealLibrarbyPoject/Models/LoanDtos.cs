namespace RealLibrarbyPoject.Models;

/// <summary>Name, email and membership number of a login account.</summary>
public record UserInfo(string UserId, string Email, string Name, string? MembershipNumber);

/// <summary>First member on a book's waiting list. Shown to whoever returns the book.</summary>
public record WaitingMember(string Name, string? MembershipNumber);

/// <summary>One loan as shown in the loan register and the overdue list.</summary>
public record LoanItem(
    int LoanId, int BookId, string Title, string Author, string Isbn,
    string MemberName, string? MembershipNumber, string MemberEmail,
    DateTime BorrowedAt, DateTime DueAt, int DaysLate);

public record LoanList(IReadOnlyList<LoanItem> Items, int TotalItems, string? Message);
