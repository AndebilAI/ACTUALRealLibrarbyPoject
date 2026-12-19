namespace RealLibrarbyPoject.Services;

/// <summary>What the service needs to know about a member before deleting them.</summary>
public record MemberDeletionInfo(
    int MemberId,
    bool IsLibrarian,
    int OpenLoans,
    int ActiveReservations,
    int OverdueLoans = 0);

/// <summary>Data access for deleting a member. Unit tests replace it with an in-memory version.</summary>
public interface IMemberDeletionStore
{
    /// <summary>Returns null if there is no member with this id.</summary>
    Task<MemberDeletionInfo?> FindAsync(int memberId);

    /// <summary>
    /// Removes the member and their login account and cancels their active reservations.
    /// Loan history is kept.
    /// </summary>
    Task DeleteAsync(int memberId);
}