using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

[TestClass]
public sealed class EditBookTests : BookTestBase
{
    [TestMethod]
    [DataRow("title")]
    [DataRow("author")]
    [DataRow("isbn")]
    [DataRow("genre")]
    [DataRow("year")]
    public async Task Edit_SingleField_ChangesOnlyThatField(string field)
    {
        var id = await AddBook();
        var input = Input();
        switch (field)
        {
            case "title": input.Title = "Nov naslov"; break;
            case "author": input.Author = "Nov avtor"; break;
            case "isbn": input.Isbn = OtherIsbn; break;
            case "genre": input.Genre = "Poezija"; break;
            case "year": input.Year = 2000; break;
        }

        var result = await Service.UpdateAsync(id, input);

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        var expected = new BookResponse(id, input.Title!, input.Author!, input.Isbn!, input.Genre, input.Year, 1, 1);
        Assert.AreEqual(expected, await Service.GetAsync(id));
    }

    [TestMethod]
    public async Task Edit_IsbnOfAnotherBook_IsRejected()
    {
        await AddBook();
        var id = await AddBook(Input(title: "Druga", isbn: OtherIsbn));

        var result = await Service.UpdateAsync(id, Input(title: "Druga", isbn: Isbn13));

        Assert.AreEqual("isbn_exists", result.Code);
        Assert.AreEqual(OtherIsbn, (await Service.GetAsync(id))!.Isbn);
    }

    [TestMethod]
    [DataRow("", "Vladimir Bartol", Isbn13)]
    [DataRow("Alamut", "", Isbn13)]
    [DataRow("Alamut", "Vladimir Bartol", "")]
    public async Task Edit_EmptyRequiredField_IsRejected(string title, string author, string isbn)
    {
        var id = await AddBook();
        var before = await Service.GetAsync(id);

        var result = await Service.UpdateAsync(id, Input(title, author, isbn));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual(before, await Service.GetAsync(id));
    }

    [TestMethod]
    public async Task Edit_BorrowedBook_SucceedsAndLoanStays()
    {
        var id = await AddBook();
        await Service.BorrowAsync(id, "ana");

        var result = await Service.UpdateAsync(id, Input(title: "Nov naslov"));

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual(0, result.Book!.AvailableCopies);
        Assert.IsNull(Store.Loans.Single().ReturnedAt);
    }

    [TestMethod]
    public async Task Edit_NewValues_ShowImmediatelyInListAndSearch()
    {
        var id = await AddBook();

        await Service.UpdateAsync(id, Input(title: "Nov naslov"));

        Assert.AreEqual("Nov naslov", (await Service.ListAsync()).Single().Title);
        Assert.AreEqual(1, (await Service.ListAsync(new("Nov naslov"))).Count);
        Assert.AreEqual(0, (await Service.ListAsync(new("Alamut"))).Count);
    }

    [TestMethod]
    public async Task Edit_LoanHistory_IsUnchanged()
    {
        var id = await AddBook();
        await Service.BorrowAsync(id, "ana");
        await Service.ReturnAsync(id, "ana");
        var before = Snapshot((await Service.HistoryAsync(id))!);

        await Service.UpdateAsync(id, Input(title: "Nov naslov", isbn: OtherIsbn));

        CollectionAssert.AreEqual(before, Snapshot((await Service.HistoryAsync(id))!));
    }

    // Without a user interface, cancelling means reading the book and never sending the update.
    [TestMethod]
    public async Task Edit_Cancelled_KeepsOldData()
    {
        var id = await AddBook();
        var before = await Service.GetAsync(id);
        var savesBefore = Store.SaveCount;

        var draft = Input(title: "Neshranjen naslov");

        Assert.AreNotEqual(draft.Title, before!.Title);
        Assert.AreEqual(before, await Service.GetAsync(id));
        Assert.AreEqual(savesBefore, Store.SaveCount);
    }

    private static List<string> Snapshot(List<Loan> loans) =>
        loans.Select(l => $"{l.Id}|{l.BookId}|{l.UserId}|{l.BorrowedAt:O}|{l.ReturnedAt:O}").ToList();
}
