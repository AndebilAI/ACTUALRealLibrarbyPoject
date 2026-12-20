using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

[TestClass]
public class MemberDeletionTests
{
    private readonly FakeMemberDeletionStore _store = new();
    private readonly MemberDeletionService _service;

    public MemberDeletionTests()
    {
        _service = new MemberDeletionService(_store);
    }

    private void AddMember(int id, bool isLibrarian = false, int openLoans = 0, int activeReservations = 0, int overdueLoans = 0) =>
    _store.Members[id] = new MemberDeletionInfo(id, isLibrarian, openLoans, activeReservations, overdueLoans);

    [TestMethod]
    public async Task Delete_MemberWithoutLoans_Confirmed_IsDeleted()
    {
        AddMember(1);

        var result = await _service.DeleteAsync(1, confirmed: true);

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual("member_deleted", result.Code);
        CollectionAssert.AreEqual(new[] { 1 }, _store.Deleted);
        Assert.IsFalse(_store.Members.ContainsKey(1));
    }

    [TestMethod]
    public async Task Delete_NotConfirmed_MemberStays()
    {
        AddMember(1);

        var result = await _service.DeleteAsync(1, confirmed: false);

        Assert.AreEqual(ResultStatus.Conflict, result.Status);
        Assert.AreEqual("confirmation_required", result.Code);
        Assert.AreEqual(0, _store.Deleted.Count);
        Assert.IsTrue(_store.Members.ContainsKey(1));
    }

    [TestMethod]
    public async Task Delete_UnknownMember_IsNotFound()
    {
        var result = await _service.DeleteAsync(99999, confirmed: true);

        Assert.AreEqual(ResultStatus.NotFound, result.Status);
        Assert.AreEqual("member_not_found", result.Code);
    }

    [TestMethod]
    public async Task Delete_MemberWithBorrowedBooks_IsRefusedWithReason()
    {
        AddMember(1, openLoans: 2);

        var result = await _service.DeleteAsync(1, confirmed: true);

        Assert.AreEqual(ResultStatus.Conflict, result.Status);
        Assert.AreEqual("has_borrowed_books", result.Code);
        StringAssert.Contains(result.Message!, "2 borrowed book(s)");
        Assert.AreEqual(0, _store.Deleted.Count);
        Assert.IsTrue(_store.Members.ContainsKey(1));
    }

    [TestMethod]
    public async Task Delete_BorrowedBooksAreReportedBeforeAskingForConfirmation()
    {
        AddMember(1, openLoans: 1);

        var result = await _service.DeleteAsync(1, confirmed: false);

        Assert.AreEqual("has_borrowed_books", result.Code);
    }

    [TestMethod]
    public async Task Delete_Librarian_IsRefused()
    {
        AddMember(1, isLibrarian: true);

        var result = await _service.DeleteAsync(1, confirmed: true);

        Assert.AreEqual(ResultStatus.Conflict, result.Status);
        Assert.AreEqual("cannot_delete_librarian", result.Code);
        Assert.AreEqual(0, _store.Deleted.Count);
    }

    [TestMethod]
    public async Task Delete_MemberWithActiveReservations_IsDeletedAndReservationsMentioned()
    {
        AddMember(1, activeReservations: 3);

        var result = await _service.DeleteAsync(1, confirmed: true);

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        StringAssert.Contains(result.Message!, "3 active reservation(s) were cancelled");
        CollectionAssert.AreEqual(new[] { 1 }, _store.Deleted);
    }

    [TestMethod]
    public async Task Delete_MemberWithoutReservations_HasNoReservationNote()
    {
        AddMember(1);

        var result = await _service.DeleteAsync(1, confirmed: true);

        Assert.AreEqual("The member has been deleted.", result.Message);
    }

    [TestMethod]
    public async Task Delete_MemberWithOverdueItems_IsRefusedWithReason()
    {
        AddMember(1, openLoans: 2, overdueLoans: 1);

        var result = await _service.DeleteAsync(1, confirmed: true);

        Assert.AreEqual(ResultStatus.Conflict, result.Status);
        Assert.AreEqual("has_overdue_items", result.Code);
        StringAssert.Contains(result.Message!, "1 overdue item(s)");
        Assert.AreEqual(0, _store.Deleted.Count);
        Assert.IsTrue(_store.Members.ContainsKey(1));
    }

    [TestMethod]
    public async Task Delete_OverdueIsReportedBeforeBorrowedBooksAndConfirmation()
    {
        AddMember(1, openLoans: 1, overdueLoans: 1);

        var result = await _service.DeleteAsync(1, confirmed: false);

        Assert.AreEqual("has_overdue_items", result.Code);
    }
}