using System.Diagnostics;
using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>US-04 Pregled zaloge</summary>
[TestClass]
public sealed class CatalogueTests : BookTestBase
{
    private async Task<PagedBooks> Page(int page = 1, int pageSize = 20, string? search = null)
    {
        var result = await Service.PageAsync(new BookQuery(Search: search, Page: page, PageSize: pageSize));
        Assert.AreEqual(ResultStatus.Ok, result.Status, result.Message);
        return result.Page!;
    }

    [TestMethod]
    public async Task Catalogue_Empty_ShowsNoBooksMessage()
    {
        var page = await Page();

        Assert.AreEqual(0, page.Items.Count);
        Assert.AreEqual(0, page.TotalItems);
        Assert.AreEqual("There are no books in the catalogue.", page.Message);
        Assert.AreEqual(1, page.Page);
        Assert.IsFalse(page.HasNext);
        Assert.IsFalse(page.HasPrevious);
    }

    [TestMethod]
    public async Task Catalogue_FewerBooksThanOnePage_IsOnePage()
    {
        await SeedBooks(5);

        var page = await Page();

        Assert.AreEqual(5, page.Items.Count);
        Assert.AreEqual(5, page.TotalItems);
        Assert.AreEqual(1, page.TotalPages);
        Assert.IsFalse(page.HasNext);
        Assert.IsFalse(page.HasPrevious);
        Assert.IsNull(page.Message);
    }

    [TestMethod]
    [DataRow(20, 1)]   // exactly one full page
    [DataRow(21, 2)]   // one book over
    [DataRow(40, 2)]
    [DataRow(41, 3)]
    public async Task Catalogue_PageCountFollowsBookCount(int books, int expectedPages)
    {
        await SeedBooks(books);

        var page = await Page();

        Assert.AreEqual(expectedPages, page.TotalPages);
        Assert.AreEqual(expectedPages, page.LastPage);
    }

    [TestMethod]
    public async Task Catalogue_MoreBooksThanOnePage_IsSplitIntoPages()
    {
        await SeedBooks(50);

        var first = await Page(1);
        var second = await Page(2);
        var third = await Page(3);

        Assert.AreEqual(3, first.TotalPages);
        Assert.AreEqual(50, first.TotalItems);
        Assert.AreEqual(20, first.Items.Count);
        Assert.AreEqual(20, second.Items.Count);
        Assert.AreEqual(10, third.Items.Count);

        // every book appears exactly once, in title order
        var titles = first.Items.Concat(second.Items).Concat(third.Items).Select(b => b.Title).ToList();
        Assert.AreEqual(50, titles.Distinct().Count());
        Assert.AreEqual("Knjiga 001", titles[0]);
        Assert.AreEqual("Knjiga 050", titles[49]);
    }

    [TestMethod]
    public async Task Catalogue_Navigation_NextPreviousFirstLast()
    {
        await SeedBooks(50);

        var first = await Page(1);
        Assert.IsFalse(first.HasPrevious);
        Assert.IsTrue(first.HasNext);
        Assert.AreEqual(1, first.FirstPage);

        var next = await Page(first.Page + 1);
        Assert.AreEqual(2, next.Page);
        Assert.IsTrue(next.HasPrevious);
        Assert.IsTrue(next.HasNext);
        Assert.AreEqual("Knjiga 021", next.Items[0].Title);

        var last = await Page(first.LastPage);
        Assert.AreEqual(3, last.Page);
        Assert.IsTrue(last.HasPrevious);
        Assert.IsFalse(last.HasNext);
        Assert.AreEqual("Knjiga 041", last.Items[0].Title);

        var previous = await Page(last.Page - 1);
        CollectionAssert.AreEqual(next.Items.Select(b => b.Id).ToList(), previous.Items.Select(b => b.Id).ToList());

        var backToFirst = await Page(first.FirstPage);
        CollectionAssert.AreEqual(first.Items.Select(b => b.Id).ToList(), backToFirst.Items.Select(b => b.Id).ToList());
    }

    [TestMethod]
    public async Task Catalogue_CustomPageSize_ChangesPages()
    {
        await SeedBooks(50);

        var page = await Page(pageSize: 10);

        Assert.AreEqual(5, page.TotalPages);
        Assert.AreEqual(10, page.Items.Count);
        Assert.AreEqual(10, page.PageSize);
    }

    [TestMethod]
    [DataRow(0, 20)]
    [DataRow(-1, 20)]
    [DataRow(1, 0)]
    [DataRow(1, 101)]
    public async Task Catalogue_InvalidPageOrPageSize_IsRejected(int page, int pageSize)
    {
        await SeedBooks(3);

        var result = await Service.PageAsync(new BookQuery(Page: page, PageSize: pageSize));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual("invalid_paging", result.Code);
        Assert.IsNull(result.Page);
    }

    [TestMethod]
    public async Task Catalogue_PageAfterTheLast_IsRejectedWithLastPage()
    {
        await SeedBooks(50);

        var result = await Service.PageAsync(new BookQuery(Page: 4));

        Assert.AreEqual("page_out_of_range", result.Code);
        StringAssert.Contains(result.Message, "last page is 3");
    }

    [TestMethod]
    public async Task Catalogue_EveryBookShowsTitleAuthorAndGenre()
    {
        await SeedBooks(25, genre: "Pravljica");

        foreach (var page in new[] { await Page(1), await Page(2) })
            foreach (var book in page.Items)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(book.Title));
                Assert.IsFalse(string.IsNullOrWhiteSpace(book.Author));
                Assert.AreEqual("Pravljica", book.Genre);
            }
    }

    [TestMethod]
    public async Task Catalogue_BookWithoutGenre_IsShownWithoutError()
    {
        await AddBook(Input("Brez zanra", "Neznan avtor", NextIsbn(), genre: null, year: null));
        await AddBook(Input("Prazen zanr", "Neznan avtor", NextIsbn(), genre: "", year: null));
        await SeedBooks(3);

        var page = await Page();

        Assert.AreEqual(5, page.Items.Count);
        var noGenre = page.Items.Where(b => b.Title is "Brez zanra" or "Prazen zanr").ToList();
        Assert.AreEqual(2, noGenre.Count);
        Assert.IsTrue(noGenre.All(b => b.Genre == null));
        Assert.IsTrue(noGenre.All(b => b.Title.Length > 0 && b.Author.Length > 0));
    }

    [TestMethod]
    public async Task Catalogue_AvailableBooks_EmptyShowsMessage()
    {
        await AddBook();
        await Service.BorrowAsync(1, "ana");

        var result = await Service.PageAsync(onlyAvailable: true);

        Assert.AreEqual(0, result.Page!.TotalItems);
        Assert.AreEqual("No books are currently available.", result.Page.Message);
    }

    // Agreed with the course: the responsiveness check uses about 50 books, not 10,000.
    [TestMethod]
    public async Task Catalogue_FiftyBooks_EveryPageLoadsQuickly()
    {
        await SeedBooks(50);

        var timer = Stopwatch.StartNew();
        for (var page = 1; page <= 3; page++) await Page(page);
        timer.Stop();

        Assert.IsTrue(timer.ElapsedMilliseconds < 2000, $"Three pages took {timer.ElapsedMilliseconds} ms");
    }
}
