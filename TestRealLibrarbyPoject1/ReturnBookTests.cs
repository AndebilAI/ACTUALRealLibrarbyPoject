using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>US-13 Vračilo knjige</summary>
[TestClass]
public sealed class ReturnBookTests : BookTestBase
{
    protected override void OnSetup()
    {
        Member("ana", "Ana Novak", "M-000001");
        Member("bor", "Bor Kovač", "M-000002");
        Member("cene", "Cene Zupan", "M-000003");
    }

    [TestMethod]
    public async Task Return_OnTime_Succeeds()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        Clock.AdvanceDays(5);

        var result = await Service.ReturnAsync(id, "ana");

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual("returned", result.Code);
        StringAssert.Contains(result.Message, "on time");
    }

    [TestMethod]
    public async Task Return_OnTheDueDate_IsStillOnTime()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        Clock.AdvanceDays(BookService.LoanPeriodDays);

        Assert.AreEqual("returned", (await Service.ReturnAsync(id, "ana")).Code);
    }

    [TestMethod]
    public async Task Return_AfterDueDate_SucceedsAndReportsDaysLate()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        Clock.AdvanceDays(BookService.LoanPeriodDays + 6);

        var result = await Service.ReturnAsync(id, "ana");

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual("returned_late", result.Code);
        StringAssert.Contains(result.Message, "6 day(s)");
        Assert.IsNotNull(Store.Loans[0].ReturnedAt);
    }

    [TestMethod]
    public async Task Return_IncreasesFreeCopiesByOne()
    {
        var id = await AddBookWithCopies(2);
        await Borrow(id, "ana");
        await Borrow(id, "bor");
        Assert.AreEqual(0, (await Service.GetAsync(id))!.AvailableCopies);

        var first = await Service.ReturnAsync(id, "ana");
        Assert.AreEqual(1, first.Book!.AvailableCopies);

        var second = await Service.ReturnAsync(id, "bor");
        Assert.AreEqual(2, second.Book!.AvailableCopies);
        Assert.AreEqual(2, (await Service.GetAsync(id))!.AvailableCopies);
    }

    [TestMethod]
    public async Task Return_RecordsReturnDateInHistory()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        Clock.AdvanceDays(3);

        await Service.ReturnAsync(id, "ana");

        var history = (await Service.HistoryAsync(id))!;
        Assert.AreEqual(1, history.Count);
        Assert.AreEqual(Clock.Now, history[0].ReturnedAt);
        Assert.AreNotEqual(history[0].BorrowedAt, history[0].ReturnedAt);
    }

    [TestMethod]
    public async Task Return_BookThatIsNotBorrowed_IsRejected()
    {
        var id = await AddBook();

        var result = await Service.ReturnAsync(id, "ana");

        Assert.AreEqual(ResultStatus.Conflict, result.Status);
        Assert.AreEqual("not_borrowed", result.Code);
        Assert.AreEqual(1, (await Service.GetAsync(id))!.AvailableCopies);
    }

    [TestMethod]
    public async Task Return_BookBorrowedByAnotherMember_IsRejected()
    {
        var id = await AddBook();
        await Borrow(id, "ana");

        var result = await Service.ReturnAsync(id, "bor");

        Assert.AreEqual("not_borrowed", result.Code);
        Assert.IsNull(Store.Loans[0].ReturnedAt);
    }

    [TestMethod]
    public async Task Return_SameLoanTwice_SecondIsRejectedAndNothingChanges()
    {
        var id = await AddBookWithCopies(2);
        await Borrow(id, "ana");
        await Service.ReturnAsync(id, "ana");
        var returnedAt = Store.Loans[0].ReturnedAt;
        Clock.AdvanceDays(1);

        var second = await Service.ReturnAsync(id, "ana");

        Assert.AreEqual(ResultStatus.Conflict, second.Status);
        Assert.AreEqual("not_borrowed", second.Code);
        Assert.AreEqual(returnedAt, Store.Loans[0].ReturnedAt);
        Assert.AreEqual(2, (await Service.GetAsync(id))!.AvailableCopies, "no extra copy appears");
    }

    [TestMethod]
    public async Task Return_BookWithWaitingList_WarnsAboutFirstWaitingMember()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        await Reserve(id, "bor");
        await Reserve(id, "cene");

        var result = await Service.ReturnAsync(id, "ana");

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.IsNotNull(result.Warning);
        StringAssert.Contains(result.Warning, "Bor Kovač");
        Assert.AreEqual("Bor Kovač", result.NextWaiting!.Name);
        Assert.AreEqual("M-000002", result.NextWaiting.MembershipNumber);
    }

    [TestMethod]
    public async Task Return_BookWithoutWaitingList_HasNoWarning()
    {
        var id = await AddBook();
        await Borrow(id, "ana");

        var result = await Service.ReturnAsync(id, "ana");

        Assert.IsNull(result.Warning);
        Assert.IsNull(result.NextWaiting);
    }

    [TestMethod]
    public async Task Return_WhenWaitingMemberCancelled_HasNoWarning()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        await Reserve(id, "bor");
        await Service.CancelReservationAsync(id, "bor");

        Assert.IsNull((await Service.ReturnAsync(id, "ana")).Warning);
    }

    [TestMethod]
    public async Task Return_WaitingMemberWithoutProfile_FallsBackToTheAccountId()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        await Reserve(id, "ghost");

        var result = await Service.ReturnAsync(id, "ana");

        Assert.AreEqual("ghost", result.NextWaiting!.Name);
    }

    [TestMethod]
    public async Task Return_UnknownBook_IsNotFound()
    {
        Assert.AreEqual(ResultStatus.NotFound, (await Service.ReturnAsync(999, "ana")).Status);
    }
}
