namespace RealLibrarbyPoject.Models;

/// <summary>Profile of a library member. One row per login account.</summary>
public class Member
{
    public const int MaxNameLength = 100;
    public const int MaxPhoneLength = 30;

    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? Phone { get; set; }

    /// <summary>Unique membership number, derived from the unique Id (for example M-000042).</summary>
    public string MembershipNumber => $"M-{Id:D6}";
}