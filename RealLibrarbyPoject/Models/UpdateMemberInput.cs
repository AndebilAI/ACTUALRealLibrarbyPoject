namespace RealLibrarbyPoject.Models;

// Properties are nullable on purpose: MemberEditService checks them and returns its own messages.
public class UpdateMemberInput
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
}