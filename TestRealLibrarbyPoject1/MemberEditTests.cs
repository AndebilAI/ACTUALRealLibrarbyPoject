using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

[TestClass]
public class MemberEditTests
{
    private readonly FakeMemberEditStore _store = new();
    private readonly MemberEditService _service;

    public MemberEditTests()
    {
        _service = new MemberEditService(_store);
        _store.Members[1] = new MemberSummary(1, "M-000001", "Jan", "Novak", "jan@example.com", "040 111 222");
        _store.Members[2] = new MemberSummary(2, "M-000002", "Ana", "Kos", "ana@example.com", null);
    }

    private static UpdateMemberInput Input(
        string? first = "Jan", string? last = "Novak", string? email = "jan@example.com", string? phone = "040 111 222") =>
        new() { FirstName = first, LastName = last, Email = email, Phone = phone };

    [TestMethod]
    public async Task Update_FirstAndLastName_IsSaved()
    {
        var result = await _service.UpdateAsync(1, Input(first: "Žana", last: "Čeh"));

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual("member_updated", result.Code);
        Assert.AreEqual("Žana", result.Member!.FirstName);
        Assert.AreEqual("Čeh", result.Member.LastName);
        Assert.AreEqual("jan@example.com", result.Member.Email);
        Assert.AreEqual("M-000001", result.Member.MembershipNumber);
        Assert.AreEqual("Žana", _store.Members[1].FirstName);
    }

    [TestMethod]
    public async Task Update_EmailAndPhone_IsSaved()
    {
        var result = await _service.UpdateAsync(1, Input(email: "new@example.com", phone: "051 333 444"));

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual("new@example.com", _store.Members[1].Email);
        Assert.AreEqual("051 333 444", _store.Members[1].Phone);
        Assert.AreEqual("Jan", _store.Members[1].FirstName);
    }

    [TestMethod]
    public async Task Update_AllFieldsAtOnce_IsSaved()
    {
        var result = await _service.UpdateAsync(1, Input("Marija", "Horvat", "marija@example.com", "031 555 666"));

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        var saved = _store.Members[1];
        Assert.AreEqual("Marija", saved.FirstName);
        Assert.AreEqual("Horvat", saved.LastName);
        Assert.AreEqual("marija@example.com", saved.Email);
        Assert.AreEqual("031 555 666", saved.Phone);
    }

    [TestMethod]
    public async Task Update_UnknownMember_IsNotFound()
    {
        var result = await _service.UpdateAsync(99999, Input());

        Assert.AreEqual(ResultStatus.NotFound, result.Status);
        Assert.AreEqual("member_not_found", result.Code);
        Assert.AreEqual(0, _store.UpdateCalls);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("abc")]
    [DataRow("a@b")]
    [DataRow("a b@c.com")]
    [DataRow("user@@example.com")]
    public async Task Update_InvalidEmail_IsRefusedAndNothingIsSaved(string email)
    {
        var result = await _service.UpdateAsync(1, Input(email: email));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual("validation_failed", result.Code);
        Assert.IsTrue(result.Errors!.ContainsKey("email"));
        Assert.AreEqual(0, _store.UpdateCalls);
    }

    [TestMethod]
    public async Task Update_EmptyFirstName_IsRefused()
    {
        var result = await _service.UpdateAsync(1, Input(first: "  "));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.IsTrue(result.Errors!.ContainsKey("firstName"));
        Assert.AreEqual(0, _store.UpdateCalls);
    }

    [TestMethod]
    public async Task Update_MissingLastName_IsRefused()
    {
        var result = await _service.UpdateAsync(1, Input(last: null));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.IsTrue(result.Errors!.ContainsKey("lastName"));
    }

    [TestMethod]
    public async Task Update_NameTooLong_IsRefused()
    {
        var result = await _service.UpdateAsync(1, Input(first: new string('a', Member.MaxNameLength + 1)));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.IsTrue(result.Errors!.ContainsKey("firstName"));
    }

    [TestMethod]
    public async Task Update_PhoneTooLong_IsRefused()
    {
        var result = await _service.UpdateAsync(1, Input(phone: new string('1', Member.MaxPhoneLength + 1)));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.IsTrue(result.Errors!.ContainsKey("phone"));
    }

    [TestMethod]
    [DataRow("ana@example.com")]
    [DataRow("ANA@EXAMPLE.COM")]
    public async Task Update_EmailOfAnotherMember_IsRefused_EvenInOtherLetterCase(string email)
    {
        var result = await _service.UpdateAsync(1, Input(email: email));

        Assert.AreEqual(ResultStatus.Conflict, result.Status);
        Assert.AreEqual("email_exists", result.Code);
        Assert.AreEqual(0, _store.UpdateCalls);
        Assert.AreEqual("jan@example.com", _store.Members[1].Email);
    }

    [TestMethod]
    public async Task Update_KeepingOwnEmail_IsAllowed()
    {
        var result = await _service.UpdateAsync(1, Input(email: "JAN@example.com"));

        Assert.AreEqual(ResultStatus.Ok, result.Status);
    }

    [TestMethod]
    public async Task Update_SpacesAroundValuesAreTrimmed()
    {
        await _service.UpdateAsync(1, Input("  Ana  ", "  Kos ", "  ana2@example.com ", " 041 000 000 "));

        var saved = _store.Members[1];
        Assert.AreEqual("Ana", saved.FirstName);
        Assert.AreEqual("Kos", saved.LastName);
        Assert.AreEqual("ana2@example.com", saved.Email);
        Assert.AreEqual("041 000 000", saved.Phone);
    }

    [TestMethod]
    public async Task Update_EmptyPhone_ClearsThePhoneNumber()
    {
        await _service.UpdateAsync(1, Input(phone: "   "));

        Assert.IsNull(_store.Members[1].Phone);
    }

    [TestMethod]
    public async Task Update_EmailRefusedByTheStore_IsReportedAndNothingChanges()
    {
        _store.RefuseEmailWith = "Email is not accepted.";

        var result = await _service.UpdateAsync(1, Input(first: "Changed"));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual("email_rejected", result.Code);
        Assert.AreEqual("Email is not accepted.", result.Errors!["email"]);
        Assert.AreEqual("Jan", _store.Members[1].FirstName);
    }

    [TestMethod]
    public async Task Update_RefusedEdit_LeavesTheDataUnchanged()
    {
        var before = _store.Members[1];

        await _service.UpdateAsync(1, Input(first: "", email: "abc"));

        Assert.AreEqual(before, _store.Members[1]);
    }
}