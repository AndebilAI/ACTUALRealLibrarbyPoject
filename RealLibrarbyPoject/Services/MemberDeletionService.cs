namespace RealLibrarbyPoject.Services;

public class MemberDeletionService
{
    private readonly IMemberDeletionStore _store;

    public MemberDeletionService(IMemberDeletionStore store)
    {
        _store = store;
    }

    public async Task<AccountResult> DeleteAsync(int memberId, bool confirmed)
    {
        var info = await _store.FindAsync(memberId);
        if (info == null)
            return new AccountResult(ResultStatus.NotFound, "member_not_found", "There is no member with this id.");

        if (info.IsLibrarian)
            return new AccountResult(ResultStatus.Conflict, "cannot_delete_librarian",
                "Librarian accounts cannot be deleted here.");

        if (info.OverdueLoans > 0)
            return new AccountResult(ResultStatus.Conflict, "has_overdue_items",
                $"The member has {info.OverdueLoans} overdue item(s) that must be returned first, so they cannot be deleted.");

        if (info.OpenLoans > 0)
            return new AccountResult(ResultStatus.Conflict, "has_borrowed_books",
                $"The member still has {info.OpenLoans} borrowed book(s) and cannot be deleted until they are returned.");

        // Refusals come first: no point asking for confirmation of something that would be refused anyway.
        if (!confirmed)
            return new AccountResult(ResultStatus.Conflict, "confirmation_required",
                "Deleting a member cannot be undone. Repeat the request with confirm=true to delete.");

        await _store.DeleteAsync(memberId);

        var reservationNote = info.ActiveReservations > 0
            ? $" {info.ActiveReservations} active reservation(s) were cancelled."
            : "";
        return new AccountResult(ResultStatus.Ok, "member_deleted", "The member has been deleted." + reservationNote);
    }
}