namespace RealLibrarbyPoject.Services;

/// <summary>EmailProblem is null when everything was saved.</summary>
public record EditStoreResult(MemberSummary? Member, string? EmailProblem = null);

public interface IMemberEditStore
{
    /// <summary>Returns null if there is no member with this id.</summary>
    Task<MemberSummary?> FindAsync(int memberId);

    /// <summary>True if another member's account already uses this email (case does not matter).</summary>
    Task<bool> EmailTakenByOtherAsync(int memberId, string email);

    /// <summary>Saves the new data (and the login email). Nothing is saved if the email is refused.</summary>
    Task<EditStoreResult> UpdateAsync(int memberId, string firstName, string lastName, string email, string? phone);
}