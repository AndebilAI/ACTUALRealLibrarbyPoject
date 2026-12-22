using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

[TestClass]
public sealed class DeleteBookTests : BookTestBase
{
    [TestMethod]
    public async Task Delete_NotBorrowedAndConfirmed_Deletes()
    {
        var id = await AddBook();

        var result = await Service.DeleteAsync(id, confirmed: true);

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.IsNull(await Service.GetAsync(id));
    }

    [TestMethod]
    public async Task Delete_NotConfirmed_KeepsBook()
    {
        var id = await AddBook();

        var result = await Service.DeleteAsync(id, confirmed: false);

        Assert.AreEqual("confirmation_required", result.Code);
        Assert.IsNotNull(await Service.GetAsync(id));
    }

    [TestMethod]
    public async Task Delete_BorrowedBook_IsRejectedWithReason()
    {
        var id = await AddBook();
        await Service.BorrowAsync(id, "ana");

        var result = await Service.DeleteAsync(id, confirmed: true);

        Assert.AreEqual("book_borrowed", result.Code);
        StringAssert.Contains(result.Message, "currently borrowed");
        Assert.IsNotNull(await Service.GetAsync(id));
    }

    [TestMethod]
    public async Task Delete_BookWithReservation_IsRejected()
    {
        var id = await AddBook();
        await Service.BorrowAsync(id, "ana");   // a book with a free copy cannot be reserved
        await Service.ReserveAsync(id, "bor");
        await Service.ReturnAsync(id, "ana");

        var result = await Service.DeleteAsync(id, confirmed: true);

        Assert.AreEqual("book_reserved", result.Code);
        Assert.IsNotNull(await Service.GetAsync(id));
    }

    [TestMethod]
    public async Task Delete_BookWithWaitingList_IsRejected()
    {
        var id = await AddBook();
        await Service.BorrowAsync(id, "ana");
        await Service.ReserveAsync(id, "bor");
        await Service.ReserveAsync(id, "cene");
        await Service.ReturnAsync(id, "ana");

        var result = await Service.DeleteAsync(id, confirmed: true);

        Assert.AreEqual("book_reserved", result.Code);
    }

    [TestMethod]
    public async Task Delete_BookWithLoanHistory_KeepsHistory()
    {
        var id = await AddBook();
        await Service.BorrowAsync(id, "ana");
        await Service.ReturnAsync(id, "ana");

        var result = await Service.DeleteAsync(id, confirmed: true);

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual(1, (await Service.HistoryAsync(id))!.Count);
    }

    [TestMethod]
    public async Task Delete_DeletedBook_IsHiddenEverywhere()
    {
        var id = await AddBook();

        await Service.DeleteAsync(id, confirmed: true);

        Assert.AreEqual(0, (await Service.ListAsync(new("Alamut"))).Count, "search");
        Assert.AreEqual(0, (await Service.ListAsync(new(Genre: "Roman"))).Count, "genre filter");
        Assert.AreEqual(0, (await Service.ListAsync(new(Author: "Bartol"))).Count, "author filter");
        Assert.AreEqual(0, (await Service.ListAsync(new(Year: 1938))).Count, "year filter");
        Assert.AreEqual(0, (await Service.ListAsync()).Count, "inventory");
        Assert.AreEqual(0, (await Service.ListAsync(onlyAvailable: true)).Count, "available");
    }

    [TestMethod]
    public async Task Borrow_CopyReservedByAnotherUser_IsRejected()
    {
        var id = await AddBook();
        await Service.BorrowAsync(id, "ana");
        await Service.ReserveAsync(id, "bor");
        await Service.ReturnAsync(id, "ana");

        Assert.AreEqual("reserved_for_others", (await Service.BorrowAsync(id, "ana")).Code);
        Assert.AreEqual(ResultStatus.Ok, (await Service.BorrowAsync(id, "bor")).Status);
    }
}
