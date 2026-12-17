using System.Security.Cryptography;
using System.Text.RegularExpressions;
using RealLibrarbyPoject.Models;

namespace RealLibrarbyPoject.Services;

public class MemberService
{
    // something@domain.tld: no spaces, exactly one @, and at least one dot inside the domain
    private static readonly Regex EmailPattern =
        new(@"^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$", RegexOptions.Compiled);

    private const int MaxEmailLength = 256;

    private readonly IMemberStore _store;

    public MemberService(IMemberStore store) => _store = store;

    public async Task<MemberResult> AddAsync(AddMemberInput input)
    {
        var firstName = input.FirstName?.Trim() ?? "";
        var lastName = input.LastName?.Trim() ?? "";
        var email = input.Email?.Trim() ?? "";
        var phone = string.IsNullOrWhiteSpace(input.Phone) ? null : input.Phone.Trim();

        var errors = new Dictionary<string, string>();

        if (firstName.Length == 0)
            errors["firstName"] = "First name is required.";
        else if (firstName.Length > Member.MaxNameLength)
            errors["firstName"] = $"First name can have at most {Member.MaxNameLength} characters.";

        if (lastName.Length == 0)
            errors["lastName"] = "Last name is required.";
        else if (lastName.Length > Member.MaxNameLength)
            errors["lastName"] = $"Last name can have at most {Member.MaxNameLength} characters.";

        if (email.Length == 0)
            errors["email"] = "Email is required.";
        else if (email.Length > MaxEmailLength || !EmailPattern.IsMatch(email))
            errors["email"] = "Email is not valid.";

        if (phone != null && phone.Length > Member.MaxPhoneLength)
            errors["phone"] = $"Phone can have at most {Member.MaxPhoneLength} characters.";

        if (errors.Count > 0)
            return new MemberResult(ResultStatus.Invalid, "validation_failed",
                "The member data is not valid.", Errors: errors);

        if (await _store.EmailExistsAsync(email))
            return new MemberResult(ResultStatus.Conflict, "email_exists",
                "A member with this email already exists.");

        var (userId, error) = await _store.CreateAccountAsync(email, RandomPassword());
        if (userId == null)
            return new MemberResult(ResultStatus.Invalid, "account_not_created", error,
                Errors: new Dictionary<string, string> { ["email"] = error ?? "The account could not be created." });

        var member = new Member { UserId = userId, FirstName = firstName, LastName = lastName, Phone = phone };
        _store.Add(member);
        await _store.SaveAsync();

        return new MemberResult(ResultStatus.Created, "member_added", "Member added.", ToResponse(member, email));
    }

    public async Task<MemberResponse?> GetAsync(int id)
    {
        var member = await _store.FindMemberAsync(id);
        if (member == null) return null;
        return ToResponse(member, await _store.EmailOfAsync(member.UserId) ?? "");
    }

    private static MemberResponse ToResponse(Member m, string email) =>
        new(m.Id, m.MembershipNumber, m.FirstName, m.LastName, email, m.Phone);

    /// <summary>The member never sees this password. They choose their own through a reset link (phase 2).</summary>
    private static string RandomPassword() =>
        "Aa1!" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
}