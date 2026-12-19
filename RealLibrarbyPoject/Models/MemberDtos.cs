namespace RealLibrarbyPoject.Models;

// Properties are nullable on purpose: MemberService validates them and returns its own messages.
public class AddMemberInput
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
}

public record MemberResponse(
    int Id, string MembershipNumber, string FirstName, string LastName, string Email, string? Phone);