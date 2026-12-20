using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>US-07 Iskanje knjig</summary>
[TestClass]
public sealed class SearchBookTests : BookTestBase
{
    private async Task SeedLiterature()
    {
        await AddBook(Input("Visoška kronika", "Ivan Tavčar", NextIsbn(), "Roman", 1919));
        await AddBook(Input("Čebelica in žabji škrat", "Živa Šček", NextIsbn(), "Pravljica", 2001));
        await AddBook(Input("Pod svobodnim soncem", "Fran Saleški Finžgar", NextIsbn(), "Roman", 1906));
        await AddBook(Input("Slovenija 100%", "Janez Novak", NextIsbn(), null, null));
    }

    private async Task<List<string>> Search(string? text) =>
        (await Service.ListAsync(new BookQuery(text))).Select(b => b.Title).ToList();

    private static void AssertOnly(string title, List<string> found) =>
        CollectionAssert.AreEqual(new List<string> { title }, found);

    [TestMethod]
    public async Task Search_ByTitle_FindsBook()
    {
        await SeedLiterature();

        AssertOnly("Visoška kronika", await Search("kronika"));
    }

    [TestMethod]
    public async Task Search_ByAuthor_FindsBook()
    {
        await SeedLiterature();

        AssertOnly("Pod svobodnim soncem", await Search("Finžgar"));
    }

    [TestMethod]
    [DataRow("visoška kronika")]
    [DataRow("VISOŠKA KRONIKA")]
    [DataRow("ViSoŠkA kRoNiKa")]
    public async Task Search_TitleInAnyCase_FindsBook(string text)
    {
        await SeedLiterature();

        AssertOnly("Visoška kronika", await Search(text));
    }

    [TestMethod]
    [DataRow("ivan tavčar")]
    [DataRow("IVAN TAVČAR")]
    [DataRow("iVaN tAvČaR")]
    public async Task Search_AuthorInAnyCase_FindsBook(string text)
    {
        await SeedLiterature();

        AssertOnly("Visoška kronika", await Search(text));
    }

    [TestMethod]
    [DataRow("Tavč")]
    [DataRow("Tavčar")]
    [DataRow("Ivan T")]
    public async Task Search_PartOfAuthor_FindsBook(string text)
    {
        await SeedLiterature();

        AssertOnly("Visoška kronika", await Search(text));
    }

    [TestMethod]
    [DataRow("Pod")]       // start of the text
    [DataRow("svo")]       // start of a word
    [DataRow("bod")]       // middle of a word
    [DataRow("nim")]       // end of a word
    [DataRow("ncem")]      // end of the text
    public async Task Search_StartMiddleAndEndOfWord_FindsBook(string text)
    {
        await SeedLiterature();

        AssertOnly("Pod svobodnim soncem", await Search(text));
    }

    [TestMethod]
    public async Task Search_SurroundingSpaces_AreIgnored()
    {
        await SeedLiterature();

        AssertOnly("Visoška kronika", await Search("   Tavč  "));
    }

    [TestMethod]
    public async Task Search_NoHits_ReturnsEmptyListWithClearMessage()
    {
        await SeedLiterature();

        var result = await Service.PageAsync(new BookQuery("zzzzz"));

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual(0, result.Page!.Items.Count);
        Assert.AreEqual(0, result.Page.TotalItems);
        Assert.AreEqual("No books match your search.", result.Page.Message);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public async Task Search_Empty_ReturnsAllBooks(string? text)
    {
        await SeedLiterature();

        var result = await Service.PageAsync(new BookQuery(text));

        Assert.AreEqual(4, result.Page!.TotalItems);
        Assert.IsNull(result.Page.Message);
    }

    [TestMethod]
    [DataRow("čebelica")]
    [DataRow("Čebelica")]
    [DataRow("žabji škrat")]
    [DataRow("Živa")]
    [DataRow("Šček")]
    public async Task Search_WithSlovenianCharacters_FindsBook(string text)
    {
        await SeedLiterature();

        AssertOnly("Čebelica in žabji škrat", await Search(text));
    }

    [TestMethod]
    [DataRow("cebelica")]
    [DataRow("CEBELICA")]
    [DataRow("zabji skrat")]
    [DataRow("ziva")]
    [DataRow("scek")]
    [DataRow("Ziva Scek")]
    public async Task Search_WithoutSlovenianCharacters_StillFindsBook(string text)
    {
        await SeedLiterature();

        AssertOnly("Čebelica in žabji škrat", await Search(text));
    }

    [TestMethod]
    public async Task Search_AuthorWithoutSlovenianCharacters_FindsBook()
    {
        await SeedLiterature();

        AssertOnly("Visoška kronika", await Search("tavcar"));
        AssertOnly("Pod svobodnim soncem", await Search("finzgar"));
    }

    [TestMethod]
    public async Task Search_WithSlovenianCharactersInText_FindsPlainBook()
    {
        await AddBook(Input("Sumi gozd", "Janez Zupan", NextIsbn()));

        AssertOnly("Sumi gozd", await Search("Šumi"));
    }

    [TestMethod]
    [DataRow("%")]
    [DataRow("_")]
    [DataRow("\\")]
    [DataRow("'; DROP TABLE Books; --")]
    [DataRow("\" OR 1=1 --")]
    [DataRow("<script>alert(1)</script>")]
    [DataRow("[a-z]+")]
    [DataRow(".*")]
    [DataRow("(((")]
    [DataRow("{0}")]
    [DataRow("😀")]
    [DataRow("\0")]
    public async Task Search_SpecialCharacters_DoNotCauseAnError(string text)
    {
        await SeedLiterature();

        var result = await Service.PageAsync(new BookQuery(text));

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.IsNotNull(result.Page);
    }

    [TestMethod]
    public async Task Search_SpecialCharacters_AreMatchedLiterally()
    {
        await SeedLiterature();

        AssertOnly("Slovenija 100%", await Search("%"));   // not "everything"
        Assert.AreEqual(0, (await Search("_")).Count);
        Assert.AreEqual(0, (await Search(".*")).Count);
        Assert.AreEqual(0, (await Search("[a-z]+")).Count);
    }

    [TestMethod]
    public async Task Search_VeryLongText_ReturnsNothingWithoutError()
    {
        await SeedLiterature();

        foreach (var text in new[] { new string('a', 100_000), new string('č', 100_000), string.Concat(Enumerable.Repeat("Ivan Tavčar ", 5_000)) })
        {
            var result = await Service.PageAsync(new BookQuery(text));

            Assert.AreEqual(ResultStatus.Ok, result.Status);
            Assert.AreEqual(0, result.Page!.TotalItems);
        }
    }

    [TestMethod]
    public async Task Search_InvalidUnicode_DoesNotThrow()
    {
        await SeedLiterature();

        var result = await Service.PageAsync(new BookQuery("\uD800"));   // a lone surrogate

        Assert.AreEqual(ResultStatus.Ok, result.Status);
    }

    [TestMethod]
    public async Task Search_DoesNotLookAtIsbn()
    {
        await SeedLiterature();

        Assert.AreEqual(0, (await Search(Store.Books[0].Isbn)).Count);
    }

    [TestMethod]
    public async Task Search_Results_AreSplitIntoPages()
    {
        await SeedBooks(25, "Zbirka");
        await SeedLiterature();

        var result = await Service.PageAsync(new BookQuery("zbirka", Page: 2));

        Assert.AreEqual(25, result.Page!.TotalItems);
        Assert.AreEqual(5, result.Page.Items.Count);
        Assert.IsTrue(result.Page.Items.All(b => b.Title.StartsWith("Zbirka")));
    }

    [TestMethod]
    public async Task Search_GenreAndAuthorFilters_IgnoreCaseAndAccents()
    {
        await SeedLiterature();

        var byGenre = await Service.ListAsync(new BookQuery(Genre: "PRAVLJICA"));
        var byAuthor = await Service.ListAsync(new BookQuery(Author: "ziva"));

        Assert.AreEqual("Čebelica in žabji škrat", byGenre.Single().Title);
        Assert.AreEqual("Čebelica in žabji škrat", byAuthor.Single().Title);
    }
}
