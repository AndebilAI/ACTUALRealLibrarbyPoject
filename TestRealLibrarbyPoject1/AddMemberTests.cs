using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

[TestClass]
public sealed class AddMemberTests : MemberTestBase
{
    [TestMethod]
    public async Task Add_AllFields_SavesMember()
    {
        var result = await Service.AddAsync(Input());

        Assert.AreEqual(ResultStatus.Created, result.Status);
        Assert.AreEqual("Žan", result.Member!.FirstName);
        Assert.AreEqual("Čebelar", result.Member.LastName);
        Assert.AreEqual("zan.cebelar@example.com", result.Member.Email);
        Assert.AreEqual("+386 40 123 456", result.Member.Phone);
        Assert.AreEqual(1, Store.Members.Count);
    }

    [TestMethod]
    public async Task Add_OnlyRequiredFields_SavesMemberWithoutPhone()
    {
        var result = await Service.AddAsync(Input(phone: null));

        Assert.AreEqual(ResultStatus.Created, result.Status);
        Assert.IsNull(result.Member!.Phone);
        Assert.AreEqual(1, Store.Members.Count);
    }

    [TestMethod]
    [DataRow("", "Novak", "ana@example.com", "firstName")]
    [DataRow("Ana", "", "ana@example.com", "lastName")]
    [DataRow("Ana", "Novak", "", "email")]
    [DataRow("   ", "Novak", "ana@example.com", "firstName")]
    public async Task Add_EmptyRequiredField_IsRejected(string first, string last, string email, string field)
    {
        var result = await Service.AddAsync(Input(first, last, email));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.IsTrue(result.Errors!.ContainsKey(field));
        Assert.AreEqual(1, result.Errors.Count);
        Assert.AreEqual(0, Store.Members.Count);
        Assert.AreEqual(0, Store.Accounts.Count);
    }

    [TestMethod]
    public async Task Add_AllRequiredFieldsEmpty_ReportsEachField()
    {
        var result = await Service.AddAsync(Input("", "", ""));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual(3, result.Errors!.Count);
        Assert.IsTrue(result.Errors.ContainsKey("firstName"));
        Assert.IsTrue(result.Errors.ContainsKey("lastName"));
        Assert.IsTrue(result.Errors.ContainsKey("email"));
    }

    [TestMethod]
    [DataRow("ana@example.com")]
    [DataRow("ana.novak@mail.example.si")]
    [DataRow("ana-maria+knjige@sub.example.com")]
    public async Task Add_ValidEmail_IsAccepted(string email)
    {
        var result = await Service.AddAsync(Input(email: email));

        Assert.AreEqual(ResultStatus.Created, result.Status);
        Assert.AreEqual(email, result.Member!.Email);
    }

    [TestMethod]
    [DataRow("ana.novak")]
    [DataRow("ana@")]
    [DataRow("@example.com")]
    [DataRow("ana@example")]
    [DataRow("ana novak@example.com")]
    [DataRow("ana@@example.com")]
    public async Task Add_InvalidEmail_IsRejected(string email)
    {
        var result = await Service.AddAsync(Input(email: email));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.IsTrue(result.Errors!.ContainsKey("email"));
        Assert.AreEqual(0, Store.Members.Count);
    }

    [TestMethod]
    public async Task Add_ExistingEmail_IsRejected()
    {
        await Service.AddAsync(Input());

        var result = await Service.AddAsync(Input(first: "Drug", last: "Član"));

        Assert.AreEqual(ResultStatus.Conflict, result.Status);
        Assert.AreEqual("email_exists", result.Code);
        Assert.AreEqual(1, Store.Members.Count);
    }

    [TestMethod]
    public async Task Add_EmailDifferingOnlyInCase_IsTreatedAsDuplicate()
    {
        await Service.AddAsync(Input(email: "zan.cebelar@example.com"));

        var result = await Service.AddAsync(Input(email: "ZAN.Cebelar@Example.COM"));

        Assert.AreEqual(ResultStatus.Conflict, result.Status);
        Assert.AreEqual("email_exists", result.Code);
        Assert.AreEqual(1, Store.Members.Count);
    }

    [TestMethod]
    public async Task Add_EachMemberGetsAUniqueMembershipNumber()
    {
        var first = await Service.AddAsync(Input());
        var second = await Service.AddAsync(Input(email: "ana.novak@example.com"));
        var third = await Service.AddAsync(Input(email: "marko@example.si"));

        var numbers = new[] { first, second, third }.Select(r => r.Member!.MembershipNumber).ToList();

        Assert.AreEqual("M-000001", numbers[0]);
        Assert.AreEqual(3, numbers.Distinct().Count());
    }

    [TestMethod]
    public async Task Add_SlovenianCharacters_ArePreserved()
    {
        var result = await Service.AddAsync(Input(first: "Črt", last: "Šuštar", email: "crt.sustar@example.com"));

        Assert.AreEqual("Črt", result.Member!.FirstName);
        Assert.AreEqual("Šuštar", result.Member.LastName);
        Assert.AreEqual("Črt", Store.Members.Single().FirstName);
        Assert.AreEqual("Šuštar", Store.Members.Single().LastName);
    }

    [TestMethod]
    public async Task Add_SurroundingSpaces_AreTrimmed()
    {
        var result = await Service.AddAsync(Input(first: "  Ana ", last: " Novak  ", email: " ana@example.com "));

        Assert.AreEqual("Ana", result.Member!.FirstName);
        Assert.AreEqual("Novak", result.Member.LastName);
        Assert.AreEqual("ana@example.com", result.Member.Email);
    }

    [TestMethod]
    public async Task Add_NameLongerThanLimit_IsRejected()
    {
        var result = await Service.AddAsync(Input(first: new string('a', 101)));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.IsTrue(result.Errors!.ContainsKey("firstName"));
    }

    [TestMethod]
    public async Task Add_PhoneLongerThanLimit_IsRejected()
    {
        var result = await Service.AddAsync(Input(phone: new string('1', 31)));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.IsTrue(result.Errors!.ContainsKey("phone"));
    }

    [TestMethod]
    public async Task Add_CreatesLoginAccountLinkedToTheMember()
    {
        var result = await Service.AddAsync(Input());

        Assert.IsTrue(Store.Accounts.ContainsKey("zan.cebelar@example.com"));
        Assert.AreEqual(Store.Accounts["zan.cebelar@example.com"], Store.Members.Single().UserId);
        Assert.AreEqual(ResultStatus.Created, result.Status);
    }
}