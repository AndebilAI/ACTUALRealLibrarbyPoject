using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>US-16 Rezervacija knjige</summary>
[TestClass]
public sealed class ReservationTests : BookTestBase
{
    private class BrokenEmailSender : IEmailSender
    {
        public Task SendAsync(EmailMessage message) => throw new InvalidOperationException("mail server down");
    }

    protected override void OnSetup()
    {
        Member("ana", "Ana Novak", "M-000001");
        Member("bor", "Bor Kovač", "M-000002");
        Member("cene", "Cene Zupan", "M-000003");
    }

    [TestMethod]
    public async Task Reserve_BorrowedBook_SucceedsWithConfirmation()
    {
        var id = await AddBook();
        await Borrow(id, "ana");

        var result = await Service.ReserveAsync(id, "bor");

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual("reserved", result.Code);
        Assert.AreEqual(1, result.QueuePosition);
        StringAssert.Contains(result.Message, "Alamut");
        StringAssert.Contains(result.Message, "number 1");
        Assert.AreEqual(1, Store.Reservations.Count(r => r.UserId == "bor" && r.IsActive));
    }

    [TestMethod]
    public async Task Reserve_BookWithFreeCopy_IsRejected()
    {
        var id = await AddBook();

        var result = await Service.ReserveAsync(id, "bor");

        Assert.AreEqual(ResultStatus.Conflict, result.Status);
        Assert.AreEqual("copy_available", result.Code);
        Assert.AreEqual(0, Store.Reservations.Count);
    }

    [TestMethod]
    public async Task Reserve_TwoCopiesOneBorrowed_IsRejectedBecauseOneIsFree()
    {
        var id = await AddBookWithCopies(2);
        await Borrow(id, "ana");

        var result = await Service.ReserveAsync(id, "bor");

        Assert.AreEqual("copy_available", result.Code);
    }

    [TestMethod]
    public async Task Reserve_TwoCopiesBothBorrowed_Succeeds()
    {
        var id = await AddBookWithCopies(2);
        await Borrow(id, "ana");
        await Borrow(id, "bor");

        var result = await Service.ReserveAsync(id, "cene");

        Assert.AreEqual(ResultStatus.Ok, result.Status);
    }

    [TestMethod]
    public async Task Reserve_SameBookTwiceBySameMember_IsRejected()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        await Reserve(id, "bor");

        var second = await Service.ReserveAsync(id, "bor");

        Assert.AreEqual(ResultStatus.Conflict, second.Status);
        Assert.AreEqual("already_reserved", second.Code);
        Assert.AreEqual(1, Store.Reservations.Count(r => r.UserId == "bor" && r.IsActive));
    }

    [TestMethod]
    public async Task Reserve_BookTheMemberHasBorrowed_IsRejected()
    {
        var id = await AddBook();
        await Borrow(id, "ana");

        var result = await Service.ReserveAsync(id, "ana");

        Assert.AreEqual(ResultStatus.Conflict, result.Status);
        Assert.AreEqual("already_borrowed", result.Code);
        Assert.AreEqual(0, Store.Reservations.Count);
    }

    [TestMethod]
    public async Task Reserve_BorrowedByMemberWhileAnotherCopyIsFree_ReportsAlreadyBorrowed()
    {
        var id = await AddBookWithCopies(2);
        await Borrow(id, "ana");

        Assert.AreEqual("already_borrowed", (await Service.ReserveAsync(id, "ana")).Code);
    }

    [TestMethod]
    public async Task Reserve_SameTitleByTwoMembers_BothSucceedInOrder()
    {
        var id = await AddBook();
        await Borrow(id, "ana");

        var bor = await Service.ReserveAsync(id, "bor");
        var cene = await Service.ReserveAsync(id, "cene");

        Assert.AreEqual(ResultStatus.Ok, bor.Status);
        Assert.AreEqual(ResultStatus.Ok, cene.Status);
        Assert.AreEqual(1, bor.QueuePosition);
        Assert.AreEqual(2, cene.QueuePosition);
        Assert.AreEqual(2, Store.Reservations.Count(r => r.IsActive));
    }

    [TestMethod]
    public async Task Reserve_MemberReceivesConfirmationEmail()
    {
        var id = await AddBook();
        await Borrow(id, "ana");

        await Reserve(id, "bor");

        Assert.AreEqual(1, Mail.Sent.Count);
        Assert.AreEqual("bor@example.com", Mail.Sent[0].To);
        StringAssert.Contains(Mail.Sent[0].Subject, "Alamut");
        StringAssert.Contains(Mail.Sent[0].Body, "number 1");
    }

    [TestMethod]
    public async Task Reserve_Rejected_SendsNoEmail()
    {
        var id = await AddBook();

        await Service.ReserveAsync(id, "bor");        // free copy
        await Borrow(id, "ana");
        await Reserve(id, "bor");
        Mail.Sent.Clear();
        await Service.ReserveAsync(id, "bor");        // second time

        Assert.AreEqual(0, Mail.Sent.Count);
    }

    [TestMethod]
    public async Task Reserve_EmailFails_ReservationStillSaved()
    {
        var service = new BookService(Store, new BrokenEmailSender(), Clock);
        var id = await AddBook();
        await Borrow(id, "ana");

        var result = await service.ReserveAsync(id, "bor");

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual(1, Store.Reservations.Count);
    }

    [TestMethod]
    public async Task Reserve_FreeCopyIsHeldForSomeoneWaiting_NewMemberJoinsTheList()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        await Reserve(id, "bor");
        await Service.ReturnAsync(id, "ana");   // the copy is free but held for Bor

        var result = await Service.ReserveAsync(id, "cene");

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual(2, result.QueuePosition);
    }

    [TestMethod]
    public async Task Reserve_UnknownBook_IsNotFound()
    {
        Assert.AreEqual(ResultStatus.NotFound, (await Service.ReserveAsync(999, "bor")).Status);
    }
}
