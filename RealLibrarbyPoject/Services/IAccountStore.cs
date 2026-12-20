namespace RealLibrarbyPoject.Services;

public record LoanRow(
    int LoanId, int BookId, string Title, string Author,
    DateTime BorrowedAt, DateTime? DueAt, DateTime? ReturnedAt);

public record ReservationRow(int BookId, string Title, string Author, DateTime ReservedAt, int Position);

public record AccountData(
    MemberSummary Member,
    IReadOnlyList<LoanRow> Loans,
    IReadOnlyList<ReservationRow> Reservations);

public interface IAccountStore
{
    /// <summary>
    /// Everything about one member's account: personal data, ALL loans (open and returned)
    /// and the active reservations with their waiting-list position.
    /// Returns null if this user has no member profile.
    /// </summary>
    Task<AccountData?> FindAsync(string userId);
}