using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>US-12 Evidenca izposoje (and loan extension, which the register shows)</summary>
[TestClass]
public sealed class LoanRegisterTests : BookTestBase
{
    protected override void OnSetup()
    {
        Member("ana", "Ana Novak", "M-000001");
        Member("bor", "Bor Kovač", "M-000002");
    }

    [TestMethod]
    public async Task Register_CurrentLoan_ShowsBookMemberAndDates()
    {
        var id = await AddBook();
        await Borrow(id, "ana");

        var list = await Service.CurrentLoansAsync();

        Assert.AreEqual(1, list.TotalItems);
        Assert.IsNull(list.Message);
        var item = list.Items[0];
        Assert.AreEqual(id, item.BookId);
        Assert.AreEqual("Alamut", item.Title);
        Assert.AreEqual("Vladimir Bartol", item.Author);
        Assert.AreEqual("Ana Novak", item.MemberName);
        Assert.AreEqual("M-000001", item.MembershipNumber);
        Assert.AreEqual("ana@example.com", item.MemberEmail);
        Assert.AreEqual(Clock.Now, item.BorrowedAt);
        Assert.AreEqual(Clock.Now.AddDays(BookService.LoanPeriodDays), item.DueAt);
        Assert.AreEqual(0, item.DaysLate);
    }

    [TestMethod]
    public async Task Register_SeveralLoansOfOneMember_AllListed()
    {
        var a = await AddBook(Input("Alamut", isbn: NextIsbn()));
        var b = await AddBook(Input("Ivan Cankar", isbn: NextIsbn()));
        var c = await AddBook(Input("Hlapci", isbn: NextIsbn()));
        await Borrow(a, "ana");
        await Borrow(b, "ana");
        await Borrow(c, "ana");

        var list = await Service.CurrentLoansAsync();

        Assert.AreEqual(3, list.TotalItems);
        Assert.IsTrue(list.Items.All(i => i.MemberName == "Ana Novak"));
        CollectionAssert.AreEqual(new[] { a, b, c }, list.Items.Select(i => i.BookId).ToArray());
    }

    [TestMethod]
    public async Task Register_SeveralCopiesOfOneBookToDifferentMembers_BothListed()
    {
        var id = await AddBookWithCopies(2);
        await Borrow(id, "ana");
        await Borrow(id, "bor");

        var list = await Service.CurrentLoansAsync();

        Assert.AreEqual(2, list.TotalItems);
        Assert.IsTrue(list.Items.All(i => i.BookId == id));
        CollectionAssert.AreEqual(new[] { "Ana Novak", "Bor Kovač" }, list.Items.Select(i => i.MemberName).ToArray());
    }

    [TestMethod]
    public async Task Register_ReturnedBook_IsNotListed()
    {
        var id = await AddBookWithCopies(2);
        await Borrow(id, "ana");
        await Borrow(id, "bor");
        await Service.ReturnAsync(id, "ana");

        var list = await Service.CurrentLoansAsync();

        Assert.AreEqual(1, list.TotalItems);
        Assert.AreEqual("Bor Kovač", list.Items[0].MemberName);
    }

    [TestMethod]
    public async Task Register_NoLoans_ShowsMessage()
    {
        await AddBook();

        var list = await Service.CurrentLoansAsync();

        Assert.AreEqual(0, list.Items.Count);
        Assert.AreEqual("There are no current loans.", list.Message);
    }

    [TestMethod]
    public async Task Register_AllReturned_ShowsMessage()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        await Service.ReturnAsync(id, "ana");

        Assert.AreEqual("There are no current loans.", (await Service.CurrentLoansAsync()).Message);
    }

    [TestMethod]
    public async Task Register_ExtendedLoan_ShowsNewDueDate()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        var original = Clock.Now.AddDays(BookService.LoanPeriodDays);

        var result = await Service.ExtendLoanAsync(Store.Loans[0].Id);
        var list = await Service.CurrentLoansAsync();

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual("extended", result.Code);
        Assert.AreEqual(original.AddDays(BookService.LoanPeriodDays), result.Loan!.DueAt);
        Assert.AreEqual(original.AddDays(BookService.LoanPeriodDays), list.Items[0].DueAt);
        StringAssert.Contains(result.Message, original.AddDays(BookService.LoanPeriodDays).ToString("yyyy-MM-dd"));
    }

    [TestMethod]
    public async Task Register_LoanWithoutDueDate_UsesTheNormalLoanPeriod()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        Store.Loans[0].DueAt = null;   // loans made before due dates existed

        var item = (await Service.CurrentLoansAsync()).Items[0];

        Assert.AreEqual(Store.Loans[0].BorrowedAt.AddDays(BookService.LoanPeriodDays), item.DueAt);
    }

    [TestMethod]
    public async Task Register_MemberWithoutProfile_ShowsTheAccountId()
    {
        var id = await AddBook();
        await Borrow(id, "ghost");

        Assert.AreEqual("ghost", (await Service.CurrentLoansAsync()).Items[0].MemberName);
    }

    [TestMethod]
    public async Task Extend_ReturnedLoan_IsRejected()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        await Service.ReturnAsync(id, "ana");

        var result = await Service.ExtendLoanAsync(Store.Loans[0].Id);

        Assert.AreEqual(ResultStatus.Conflict, result.Status);
        Assert.AreEqual("loan_returned", result.Code);
    }

    [TestMethod]
    public async Task Extend_UnknownLoan_IsNotFound()
    {
        var result = await Service.ExtendLoanAsync(999);

        Assert.AreEqual(ResultStatus.NotFound, result.Status);
        Assert.AreEqual("loan_not_found", result.Code);
    }

    [TestMethod]
    public async Task Extend_OverdueLoan_IsExtendedFromToday()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        Clock.AdvanceDays(BookService.LoanPeriodDays + 30);

        var result = await Service.ExtendLoanAsync(Store.Loans[0].Id);

        Assert.AreEqual(Clock.Now.AddDays(BookService.LoanPeriodDays), result.Loan!.DueAt);
        Assert.AreEqual(0, result.Loan.DaysLate);
    }
}
