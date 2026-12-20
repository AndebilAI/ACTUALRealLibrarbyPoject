namespace RealLibrarbyPoject.Services;

public record AccountLoan(
    int LoanId, int BookId, string Title, string Author,
    DateTime BorrowedAt, DateTime? DueAt, bool IsOverdue);

public record AccountReservation(int BookId, string Title, string Author, DateTime ReservedAt, int Position);

public record AccountHistoryItem(
    int LoanId, int BookId, string Title, string Author, DateTime BorrowedAt, DateTime ReturnedAt);

public record AccountView(
    MemberSummary Member,
    IReadOnlyList<AccountLoan> ActiveLoans,
    IReadOnlyList<AccountReservation> ActiveReservations,
    IReadOnlyList<AccountHistoryItem> LoanHistory);

public record MyAccountResult(ResultStatus Status, string Code, string? Message, AccountView? Account);

public class MyAccountService
{
    private readonly IAccountStore _store;

    public MyAccountService(IAccountStore store)
    {
        _store = store;
    }

    public async Task<MyAccountResult> GetAsync(string userId, DateTime utcNow)
    {
        var data = await _store.FindAsync(userId);
        if (data == null)
            return new MyAccountResult(ResultStatus.NotFound, "no_member_profile",
                "This account has no member profile.", null);

        var activeLoans = data.Loans
            .Where(l => l.ReturnedAt == null)
            .OrderBy(l => l.BorrowedAt)
            .Select(l => new AccountLoan(l.LoanId, l.BookId, l.Title, l.Author, l.BorrowedAt, l.DueAt,
                IsOverdue: l.DueAt != null && l.DueAt < utcNow))
            .ToList();

        var history = data.Loans
            .Where(l => l.ReturnedAt != null)
            .OrderByDescending(l => l.ReturnedAt)
            .Select(l => new AccountHistoryItem(l.LoanId, l.BookId, l.Title, l.Author, l.BorrowedAt, l.ReturnedAt!.Value))
            .ToList();

        var reservations = data.Reservations
            .OrderBy(r => r.ReservedAt)
            .Select(r => new AccountReservation(r.BookId, r.Title, r.Author, r.ReservedAt, r.Position))
            .ToList();

        var message = activeLoans.Count == 0 && reservations.Count == 0
            ? "You have no active loans or reservations."
            : null;

        return new MyAccountResult(ResultStatus.Ok, "account",
            message, new AccountView(data.Member, activeLoans, reservations, history));
    }
}