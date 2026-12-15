using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

[TestClass]
public sealed class AddBookTests : BookTestBase
{
    [TestMethod]
    public async Task Add_AllRequiredFields_SavesBook()
    {
        var result = await Service.AddAsync(Input());

        Assert.AreEqual(ResultStatus.Created, result.Status);
        Assert.AreEqual("Alamut", result.Book!.Title);
        Assert.AreEqual("Vladimir Bartol", result.Book.Author);
        Assert.AreEqual(Isbn13, result.Book.Isbn);
        Assert.AreEqual(1, result.Book.TotalCopies);
    }

    [TestMethod]
    [DataRow("", "Vladimir Bartol", Isbn13, "title")]
    [DataRow("Alamut", "", Isbn13, "author")]
    [DataRow("Alamut", "Vladimir Bartol", "", "isbn")]
    public async Task Add_EmptyRequiredField_IsRejected(string title, string author, string isbn, string field)
    {
        var result = await Service.AddAsync(Input(title, author, isbn));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.IsTrue(result.Errors!.ContainsKey(field));
        Assert.AreEqual(1, result.Errors.Count);
        Assert.AreEqual(0, Store.Books.Count);
    }

    [TestMethod]
    public async Task Add_ExistingIsbn_IsNotSavedAndAsksAboutCopies()
    {
        await AddBook();

        var result = await Service.AddAsync(Input(title: "Drug naslov"));

        Assert.AreEqual(ResultStatus.Conflict, result.Status);
        Assert.AreEqual("isbn_exists", result.Code);
        StringAssert.Contains(result.Message, "Increase the number of copies?");
        Assert.AreEqual(1, Store.Books.Count);
        Assert.AreEqual(1, Store.Books[0].TotalCopies);
    }

    [TestMethod]
    public async Task Add_ExistingIsbn_AnswerYes_AddsOneCopy()
    {
        await AddBook();

        var result = await Service.AddAsync(Input(increase: true));

        Assert.AreEqual("copies_increased", result.Code);
        Assert.AreEqual(2, result.Book!.TotalCopies);
        Assert.AreEqual(1, Store.Books.Count);
    }

    [TestMethod]
    public async Task Add_ExistingIsbn_AnswerNo_SavesNothing()
    {
        await AddBook();
        var savesBefore = Store.SaveCount;

        var result = await Service.AddAsync(Input(title: "Drug naslov", increase: false));

        Assert.AreEqual("nothing_saved", result.Code);
        Assert.AreEqual(savesBefore, Store.SaveCount);
        Assert.AreEqual(1, Store.Books.Count);
        Assert.AreEqual("Alamut", Store.Books[0].Title);
        Assert.AreEqual(1, Store.Books[0].TotalCopies);
    }

    [TestMethod]
    [DataRow(Isbn10)]
    [DataRow(Isbn13)]
    [DataRow("080442957X")]
    public async Task Add_ValidIsbn10Or13_IsAccepted(string isbn)
    {
        var result = await Service.AddAsync(Input(isbn: isbn));

        Assert.AreEqual(ResultStatus.Created, result.Status);
    }

    [TestMethod]
    [DataRow("0306406153")]
    [DataRow("9780306406158")]
    [DataRow("12345")]
    [DataRow("abcdefghij")]
    public async Task Add_InvalidIsbn_IsRejected(string isbn)
    {
        var result = await Service.AddAsync(Input(isbn: isbn));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.IsTrue(result.Errors!.ContainsKey("isbn"));
    }

    [TestMethod]
    public async Task Add_Isbn10AndIsbn13OfSameEdition_AreTheSameBook()
    {
        await AddBook(Input(isbn: Isbn13));

        var result = await Service.AddAsync(Input(isbn: Isbn10));

        Assert.AreEqual("isbn_exists", result.Code);
    }

    [TestMethod]
    [DataRow("978-0-306-40615-7")]
    [DataRow("978 0 306 40615 7")]
    [DataRow("  978-0306406157 ")]
    public async Task Add_IsbnWithSpacesOrHyphens_IsNormalised(string isbn)
    {
        var result = await Service.AddAsync(Input(isbn: isbn));

        Assert.AreEqual(Isbn13, result.Book!.Isbn);
    }

    [TestMethod]
    public async Task Add_EmptyGenreAndYear_SavesBook()
    {
        var result = await Service.AddAsync(Input(genre: "", year: null));

        Assert.AreEqual(ResultStatus.Created, result.Status);
        Assert.IsNull(result.Book!.Genre);
        Assert.IsNull(result.Book.Year);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(255)]
    public async Task Add_TitleAtLengthLimits_IsAccepted(int length)
    {
        var result = await Service.AddAsync(Input(title: new string('a', length)));

        Assert.AreEqual(ResultStatus.Created, result.Status);
        Assert.AreEqual(length, result.Book!.Title.Length);
    }

    [TestMethod]
    public async Task Add_Title256Characters_IsRejected()
    {
        var result = await Service.AddAsync(Input(title: new string('a', 256)));

        Assert.IsTrue(result.Errors!.ContainsKey("title"));
    }

    [TestMethod]
    public async Task Add_SlovenianCharacters_ArePreservedAndSearchable()
    {
        await AddBook(Input(title: "Čebelica in žabji škrat", author: "Živa Šček"));

        var found = await Service.ListAsync(new("čebelica"));

        Assert.AreEqual("Čebelica in žabji škrat", found.Single().Title);
        Assert.AreEqual("Živa Šček", found.Single().Author);
    }

    [TestMethod]
    public async Task Add_NewBook_IsVisibleInInventory()
    {
        var id = await AddBook();

        var inventory = await Service.ListAsync();

        Assert.AreEqual(id, inventory.Single().Id);
        Assert.AreEqual(1, inventory.Single().AvailableCopies);
    }
}
