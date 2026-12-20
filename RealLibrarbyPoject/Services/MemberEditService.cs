using System.Text.RegularExpressions;
using RealLibrarbyPoject.Models;

namespace RealLibrarbyPoject.Services;

public record MemberEditResult(
    ResultStatus Status,
    string Code,
    string Message,
    MemberSummary? Member = null,
    IReadOnlyDictionary<string, string>? Errors = null);

public class MemberEditService
{
    // something@domain.tld: no spaces, exactly one @, and at least one dot inside the domain
    private static readonly Regex EmailPattern =
        new(@"^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$", RegexOptions.Compiled);

    public const int MaxEmailLength = 256;

    private readonly IMemberEditStore _store;

    public MemberEditService(IMemberEditStore store)
    {
        _store = store;
    }

    public async Task<MemberEditResult> UpdateAsync(int memberId, UpdateMemberInput input)
    {
        if (await _store.FindAsync(memberId) == null)
            return new MemberEditResult(ResultStatus.NotFound, "member_not_found", "There is no member with this id.");

        var firstName = input.FirstName?.Trim() ?? "";
        var lastName = input.LastName?.Trim() ?? "";
        var email = input.Email?.Trim() ?? "";
        var phone = string.IsNullOrWhiteSpace(input.Phone) ? null : input.Phone.Trim();

        var errors = new Dictionary<string, string>();
        CheckName("firstName", "first name", firstName);
        CheckName("lastName", "last name", lastName);

        if (email.Length == 0) errors["email"] = "Email is required.";
        else if (email.Length > MaxEmailLength || !EmailPattern.IsMatch(email)) errors["email"] = "Email is not valid.";

        if (phone != null && phone.Length > Member.MaxPhoneLength)
            errors["phone"] = $"The phone number can have at most {Member.MaxPhoneLength} characters.";

        if (errors.Count > 0)
            return new MemberEditResult(ResultStatus.Invalid, "validation_failed", "Some fields are not valid.", Errors: errors);

        if (await _store.EmailTakenByOtherAsync(memberId, email))
            return EmailExists();

        var saved = await _store.UpdateAsync(memberId, firstName, lastName, email, phone);
        if (saved.EmailProblem != null)
            return new MemberEditResult(ResultStatus.Invalid, "email_rejected", saved.EmailProblem,
                Errors: new Dictionary<string, string> { ["email"] = saved.EmailProblem });

        return new MemberEditResult(ResultStatus.Ok, "member_updated", "The member has been updated.", saved.Member);

        void CheckName(string key, string label, string value)
        {
            if (value.Length == 0) errors[key] = $"The {label} is required.";
            else if (value.Length > Member.MaxNameLength)
                errors[key] = $"The {label} can have at most {Member.MaxNameLength} characters.";
        }
    }

    private static MemberEditResult EmailExists() =>
        new(ResultStatus.Conflict, "email_exists", "Another member already uses this email.",
            Errors: new Dictionary<string, string> { ["email"] = "Another member already uses this email." });
}