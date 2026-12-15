using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

public abstract class BookTestBase
{
    protected const string Isbn13 = "9780306406157";
    protected const string Isbn10 = "0306406152";   // same edition as Isbn13
    protected const string OtherIsbn = "9789610123453";

    protected FakeLibraryStore Store = null!;
    protected BookService Service = null!;

    [TestInitialize]
    public void Setup()
    {
        Store = new FakeLibraryStore();
        Service = new BookService(Store);
    }

    protected static AddBookInput Input(string? title = "Alamut", string? author = "Vladimir Bartol",
        string? isbn = Isbn13, string? genre = "Roman", int? year = 1938, bool? increase = null) =>
        new() { Title = title, Author = author, Isbn = isbn, Genre = genre, Year = year, IncreaseCopies = increase };

    protected async Task<int> AddBook(AddBookInput? input = null)
    {
        var result = await Service.AddAsync(input ?? Input());
        Assert.AreEqual(ResultStatus.Created, result.Status);
        return result.Book!.Id;
    }
}
