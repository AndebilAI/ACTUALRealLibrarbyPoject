using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>US-14 Pregled zamud</summary>
[TestClass]
public sealed class OverdueTests : BookTestBase
{
    protected override void OnSetup()
    {
        Member("ana", "Ana Novak", "M-000001");
        Member("bor", "Bor Kovač", "M-000002");
    }

    /// <summary>Borrows a book and moves the clock so the loan is this many days past its due date.</summary>
    private async Task<int> BorrowedAndLate(string userId, int daysLate, string title = "Alamut")
    {
        var id = await AddBook(Input(title, isbn: NextIsbn()));
        await Borrow(id, userId);
        Clock.AdvanceDays(0);
        // put the due date in the past instead of moving the clock, so several loans can differ
        var loan = Store.Loans.Last();
        loan.DueAt = Clock.Now.AddDays(-daysLate);
        return id;
    }

    [TestMethod]
    public async Task Overdue_LoanPastDueDate_IsShown()
    {
        var id = await BorrowedAndLate("ana", 5);

        var list = await Service.OverdueLoansAsync();

        Assert.AreEqual(1, list.TotalItems);
        Assert.AreEqual(id, list.Items[0].BookId);
        Assert.AreEqual("Ana Novak", list.Items[0].MemberName);
        Assert.IsNull(list.Message);
    }

    [TestMethod]
    public async Task Overdue_LoanNotYetDue_IsNotShown()
    {
        await BorrowedAndLate("ana", -3);   // due in 3 days

        var list = await Service.OverdueLoansAsync();

        Assert.AreEqual(0, list.Items.Count);
    }

    [TestMethod]
    public async Task Overdue_FreshLoanBecomesOverdueOnlyAfterTheLoanPeriod()
    {
        var id = await AddBook();
        await Borrow(id, "ana");

        Clock.AdvanceDays(BookService.LoanPeriodDays);
        Assert.AreEqual(0, (await Service.OverdueLoansAsync()).Items.Count, "due today");

        Clock.AdvanceDays(1);
        Assert.AreEqual(1, (await Service.OverdueLoansAsync()).Items.Count, "due yesterday");
    }

    [TestMethod]
    public async Task Overdue_DueToday_IsNotLate()
    {
        await BorrowedAndLate("ana", 0);

        var list = await Service.OverdueLoansAsync();

        Assert.AreEqual(0, list.Items.Count);
        Assert.AreEqual("There are no overdue loans.", list.Message);
        Assert.AreEqual(0, (await Service.CurrentLoansAsync()).Items[0].DaysLate);
    }

    [TestMethod]
    public async Task Overdue_DueToday_StaysNotLateUntilMidnight()
    {
        await BorrowedAndLate("ana", 0);
        Clock.AdvanceDays(0);
        var loan = Store.Loans[0];
        loan.DueAt = new DateTime(2026, 12, 21, 8, 0, 0, DateTimeKind.Utc);

        var lateEvening = new BookService(Store, Mail, new TestClock(new DateTime(2026, 12, 21, 23, 59, 0, DateTimeKind.Utc)));
        var nextMorning = new BookService(Store, Mail, new TestClock(new DateTime(2026, 12, 22, 0, 1, 0, DateTimeKind.Utc)));

        Assert.AreEqual(0, (await lateEvening.OverdueLoansAsync()).Items.Count);
        Assert.AreEqual(1, (await nextMorning.OverdueLoansAsync()).Items[0].DaysLate);
    }

    [TestMethod]
    public async Task Overdue_DueYesterday_IsOneDayLate()
    {
        await BorrowedAndLate("ana", 1);

        var list = await Service.OverdueLoansAsync();

        Assert.AreEqual(1, list.Items.Count);
        Assert.AreEqual(1, list.Items[0].DaysLate);
    }

    [TestMethod]
    [DataRow(2)]
    [DataRow(7)]
    [DataRow(30)]
    [DataRow(365)]
    public async Task Overdue_ShowsTheCorrectNumberOfDays(int days)
    {
        await BorrowedAndLate("ana", days);

        Assert.AreEqual(days, (await Service.OverdueLoansAsync()).Items[0].DaysLate);
    }

    [TestMethod]
    public async Task Overdue_EachLoanShowsItsOwnNumberOfDays()
    {
        var a = await BorrowedAndLate("ana", 3, "Prva");
        var b = await BorrowedAndLate("bor", 10, "Druga");
        var c = await BorrowedAndLate("ana", 1, "Tretja");

        var days = (await Service.OverdueLoansAsync()).Items.ToDictionary(i => i.BookId, i => i.DaysLate);

        Assert.AreEqual(3, days[a]);
        Assert.AreEqual(10, days[b]);
        Assert.AreEqual(1, days[c]);
    }

    [TestMethod]
    public async Task Overdue_IsSortedLongestFirst()
    {
        var a = await BorrowedAndLate("ana", 3, "Prva");
        var b = await BorrowedAndLate("bor", 10, "Druga");
        var c = await BorrowedAndLate("ana", 1, "Tretja");
        var d = await BorrowedAndLate("bor", 6, "Cetrta");

        var list = await Service.OverdueLoansAsync();

        CollectionAssert.AreEqual(new[] { b, d, a, c }, list.Items.Select(i => i.BookId).ToArray());
        CollectionAssert.AreEqual(new[] { 10, 6, 3, 1 }, list.Items.Select(i => i.DaysLate).ToArray());
    }

    [TestMethod]
    public async Task Overdue_MixedWithLoansThatAreNotLate_ListsOnlyTheLate()
    {
        await BorrowedAndLate("ana", 4, "Zamuda");
        await BorrowedAndLate("bor", -5, "Ok");
        await BorrowedAndLate("bor", 0, "Danes");

        var list = await Service.OverdueLoansAsync();

        Assert.AreEqual(1, list.Items.Count);
        Assert.AreEqual("Zamuda", list.Items[0].Title);
        Assert.AreEqual(3, (await Service.CurrentLoansAsync()).TotalItems);
    }

    [TestMethod]
    public async Task Overdue_DisappearsAfterReturn()
    {
        var id = await BorrowedAndLate("ana", 5);
        Assert.AreEqual(1, (await Service.OverdueLoansAsync()).Items.Count);

        await Service.ReturnAsync(id, "ana");

        var list = await Service.OverdueLoansAsync();
        Assert.AreEqual(0, list.Items.Count);
        Assert.AreEqual("There are no overdue loans.", list.Message);
    }

    [TestMethod]
    public async Task Overdue_DisappearsAfterExtension()
    {
        await BorrowedAndLate("ana", 5);
        Assert.AreEqual(1, (await Service.OverdueLoansAsync()).Items.Count);

        var extended = await Service.ExtendLoanAsync(Store.Loans[0].Id);

        Assert.AreEqual(ResultStatus.Ok, extended.Status);
        Assert.AreEqual(0, (await Service.OverdueLoansAsync()).Items.Count);
        Assert.AreEqual(1, (await Service.CurrentLoansAsync()).TotalItems, "still borrowed");
    }

    [TestMethod]
    public async Task Overdue_ExtendedLoanBecomesOverdueAgainWhenTheNewDateIsPassed()
    {
        await BorrowedAndLate("ana", 5);
        await Service.ExtendLoanAsync(Store.Loans[0].Id);

        Clock.AdvanceDays(BookService.LoanPeriodDays + 2);

        Assert.AreEqual(2, (await Service.OverdueLoansAsync()).Items[0].DaysLate);
    }

    [TestMethod]
    public async Task Overdue_NoLoansAtAll_ShowsMessage()
    {
        var list = await Service.OverdueLoansAsync();

        Assert.AreEqual(0, list.Items.Count);
        Assert.AreEqual(0, list.TotalItems);
        Assert.AreEqual("There are no overdue loans.", list.Message);
    }
}
