using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>US-05 Pregled trenutno razpoložljivih knjig</summary>
[TestClass]
public sealed class AvailableBooksTests : BookTestBase
{
    private async Task<PagedBooks> Available(string? search = null)
    {
        var result = await Service.PageAsync(new BookQuery(Search: search), onlyAvailable: true);
        Assert.AreEqual(ResultStatus.Ok, result.Status, result.Message);
        return result.Page!;
    }

    [TestMethod]
    public async Task Available_BookWithAFreeCopy_IsShown()
    {
        await AddBook();

        var page = await Available();

        Assert.AreEqual(1, page.Items.Count);
        Assert.AreEqual(1, page.Items[0].AvailableCopies);
        Assert.IsNull(page.Message);
    }

    [TestMethod]
    public async Task Available_BookWithSomeCopiesBorrowed_IsShownWithFreeCount()
    {
        var id = await AddBookWithCopies(3);
        await Borrow(id, "ana");

        var page = await Available();

        Assert.AreEqual(1, page.Items.Count);
        Assert.AreEqual(2, page.Items[0].AvailableCopies);
        Assert.AreEqual(3, page.Items[0].TotalCopies);
    }

    [TestMethod]
    public async Task Available_BookWithoutFreeCopies_IsNotShown()
    {
        var free = await AddBook(Input("Prosta", isbn: NextIsbn()));
        var taken = await AddBook(Input("Zasedena", isbn: NextIsbn()));
        await Borrow(taken, "ana");

        var page = await Available();

        CollectionAssert.AreEqual(new[] { free }, page.Items.Select(b => b.Id).ToArray());
    }

    [TestMethod]
    public async Task Available_BorrowingTheLastFreeCopy_RemovesTheBook()
    {
        var id = await AddBookWithCopies(2);
        await Borrow(id, "ana");
        Assert.AreEqual(1, (await Available()).Items.Count, "one copy is still free");

        await Borrow(id, "bor");

        var page = await Available();
        Assert.AreEqual(0, page.Items.Count);
        Assert.AreEqual("No books are currently available.", page.Message);
    }

    [TestMethod]
    public async Task Available_ReturningTheLastCopy_BringsTheBookBack()
    {
        var id = await AddBook();
        await Borrow(id, "ana");
        Assert.AreEqual(0, (await Available()).Items.Count);

        await Service.ReturnAsync(id, "ana");

        var page = await Available();
        Assert.AreEqual(1, page.Items.Count);
        Assert.AreEqual(id, page.Items[0].Id);
    }

    [TestMethod]
    public async Task Available_NoBooksAtAll_ShowsMessage()
    {
        var page = await Available();

        Assert.AreEqual(0, page.Items.Count);
        Assert.AreEqual("No books are currently available.", page.Message);
    }

    [TestMethod]
    public async Task Available_EveryBookBorrowed_ShowsMessage()
    {
        var a = await AddBook(Input("Prva", isbn: NextIsbn()));
        var b = await AddBook(Input("Druga", isbn: NextIsbn()));
        await Borrow(a, "ana");
        await Borrow(b, "ana");

        Assert.AreEqual("No books are currently available.", (await Available()).Message);
    }

    [TestMethod]
    public async Task Available_SearchMatchesOnlyBorrowedBooks_SaysNoneAvailable()
    {
        var id = await AddBook(Input("Zasedena", isbn: NextIsbn()));
        await AddBook(Input("Prosta", isbn: NextIsbn()));
        await Borrow(id, "ana");

        var page = await Available("zasedena");

        Assert.AreEqual(0, page.Items.Count);
        Assert.AreEqual("No books are currently available.", page.Message);
    }

    [TestMethod]
    public async Task Available_SearchMatchesNothing_SaysNoMatch()
    {
        await AddBook();

        Assert.AreEqual("No books match your search.", (await Available("zzzz")).Message);
    }

    [TestMethod]
    public async Task Available_DeletedBook_IsNotShown()
    {
        var id = await AddBook();
        await Service.DeleteAsync(id, confirmed: true);

        Assert.AreEqual(0, (await Available()).Items.Count);
    }
}
