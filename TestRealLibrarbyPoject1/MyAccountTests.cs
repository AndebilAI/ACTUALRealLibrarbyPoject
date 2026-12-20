using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

[TestClass]
public class MyAccountTests
{
    private static readonly DateTime Now = new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeAccountStore _store = new();
    private readonly MyAccountService _service;

    public MyAccountTests()
    {
        _service = new MyAccountService(_store);
    }

    private static MemberSummary Member(int id, string first, string last) =>
        new(id, $"M-{id:D6}", first, last, $"{first.ToLower()}@example.com", "040 123 456");

    private static LoanRow Loan(int id, int bookId, DateTime borrowedAt, DateTime? dueAt, DateTime? returnedAt = null) =>
        new(id, bookId, $"Book {bookId}", "Some Author", borrowedAt, dueAt, returnedAt);

    private void AddAccount(string userId, MemberSummary member,
        IReadOnlyList<LoanRow>? loans = null, IReadOnlyList<ReservationRow>? reservations = null) =>
        _store.Accounts[userId] = new AccountData(member, loans ?? new List<LoanRow>(), reservations ?? new List<ReservationRow>());

    [TestMethod]
    public async Task Get_AccountWithoutMemberProfile_IsNotFound()
    {
        var result = await _service.GetAsync("nobody", Now);

        Assert.AreEqual(ResultStatus.NotFound, result.Status);
        Assert.AreEqual("no_member_profile", result.Code);
        Assert.IsNull(result.Account);
    }

    [TestMethod]
    public async Task Get_ShowsThePersonalData()
    {
        var member = Member(7, "Jan", "Novak");
        AddAccount("u1", member);

        var result = await _service.GetAsync("u1", Now);

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual(member, result.Account!.Member);
    }

    [TestMethod]
    public async Task Get_NoLoansAndNoReservations_GivesTheMessageAndEmptyLists()
    {
        AddAccount("u1", Member(1, "Jan", "Novak"));

        var result = await _service.GetAsync("u1", Now);

        Assert.AreEqual("You have no active loans or reservations.", result.Message);
        Assert.AreEqual(0, result.Account!.ActiveLoans.Count);
        Assert.AreEqual(0, result.Account.ActiveReservations.Count);
        Assert.AreEqual(0, result.Account.LoanHistory.Count);
    }

    [TestMethod]
    public async Task Get_ActiveLoans_AreListedOldestFirstAndOverdueIsFlagged()
    {
        AddAccount("u1", Member(1, "Jan", "Novak"), loans: new[]
        {
            Loan(1, 10, Now.AddDays(-10), Now.AddDays(-1)),   // past its due date
            Loan(2, 20, Now.AddDays(-2), Now.AddDays(12)),    // still on time
            Loan(3, 30, Now.AddDays(-20), null)               // made before due dates existed
        });

        var result = await _service.GetAsync("u1", Now);

        var loans = result.Account!.ActiveLoans;
        CollectionAssert.AreEqual(new[] { 3, 1, 2 }, loans.Select(l => l.LoanId).ToList());
        CollectionAssert.AreEqual(new[] { false, true, false }, loans.Select(l => l.IsOverdue).ToList());
        Assert.IsNull(result.Message);
    }

    [TestMethod]
    public async Task Get_ReturnedLoans_GoToTheHistoryNewestFirst()
    {
        AddAccount("u1", Member(1, "Jan", "Novak"), loans: new[]
        {
            Loan(1, 10, Now.AddDays(-30), Now.AddDays(-16), returnedAt: Now.AddDays(-5)),
            Loan(2, 20, Now.AddDays(-9), Now.AddDays(5), returnedAt: Now.AddDays(-1))
        });

        var result = await _service.GetAsync("u1", Now);

        Assert.AreEqual(0, result.Account!.ActiveLoans.Count);
        CollectionAssert.AreEqual(new[] { 2, 1 }, result.Account.LoanHistory.Select(l => l.LoanId).ToList());
    }

    [TestMethod]
    public async Task Get_Reservations_AreListedWithTheirWaitingListPosition()
    {
        AddAccount("u1", Member(1, "Jan", "Novak"), reservations: new[]
        {
            new ReservationRow(20, "Book 20", "Some Author", Now.AddDays(-1), 3),
            new ReservationRow(10, "Book 10", "Some Author", Now.AddDays(-3), 1)
        });

        var result = await _service.GetAsync("u1", Now);

        var reservations = result.Account!.ActiveReservations;
        CollectionAssert.AreEqual(new[] { 10, 20 }, reservations.Select(r => r.BookId).ToList());
        CollectionAssert.AreEqual(new[] { 1, 3 }, reservations.Select(r => r.Position).ToList());
        Assert.IsNull(result.Message);
    }

    [TestMethod]
    public async Task Get_OnlyHistory_StillGivesTheNoActiveItemsMessage()
    {
        AddAccount("u1", Member(1, "Jan", "Novak"), loans: new[]
        {
            Loan(1, 10, Now.AddDays(-30), Now.AddDays(-16), returnedAt: Now.AddDays(-5))
        });

        var result = await _service.GetAsync("u1", Now);

        Assert.AreEqual("You have no active loans or reservations.", result.Message);
        Assert.AreEqual(1, result.Account!.LoanHistory.Count);
    }

    [TestMethod]
    public async Task Get_LoanAndReservation_HaveNoEmptyMessage()
    {
        AddAccount("u1", Member(1, "Jan", "Novak"),
            loans: new[] { Loan(1, 10, Now.AddDays(-2), Now.AddDays(12)) },
            reservations: new[] { new ReservationRow(20, "Book 20", "Some Author", Now.AddDays(-1), 2) });

        var result = await _service.GetAsync("u1", Now);

        Assert.IsNull(result.Message);
        Assert.AreEqual(1, result.Account!.ActiveLoans.Count);
        Assert.AreEqual(1, result.Account.ActiveReservations.Count);
    }

    [TestMethod]
    public async Task Get_EachMemberSeesOnlyTheirOwnData()
    {
        AddAccount("u1", Member(1, "Jan", "Novak"), loans: new[] { Loan(1, 10, Now.AddDays(-2), Now.AddDays(12)) });
        AddAccount("u2", Member(2, "Ana", "Kos"));

        var first = await _service.GetAsync("u1", Now);
        var second = await _service.GetAsync("u2", Now);

        Assert.AreEqual("Jan", first.Account!.Member.FirstName);
        Assert.AreEqual(1, first.Account.ActiveLoans.Count);
        Assert.AreEqual("Ana", second.Account!.Member.FirstName);
        Assert.AreEqual(0, second.Account.ActiveLoans.Count);
    }
}