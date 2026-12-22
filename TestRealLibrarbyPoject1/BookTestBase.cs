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
    protected FakeEmailSender Mail = null!;
    protected TestClock Clock = null!;

    [TestInitialize]
    public void Setup()
    {
        Store = new FakeLibraryStore();
        Mail = new FakeEmailSender();
        Clock = new TestClock(new DateTime(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc));
        Service = new BookService(Store, Mail, Clock);
        OnSetup();
    }

    /// <summary>Lets a test class add its own starting data after the store and service exist.</summary>
    protected virtual void OnSetup() { }

    protected static AddBookInput Input(string? title = "Alamut", string? author = "Vladimir Bartol",
        string? isbn = Isbn13, string? genre = "Roman", int? year = 1938, bool? increase = null) =>
        new() { Title = title, Author = author, Isbn = isbn, Genre = genre, Year = year, IncreaseCopies = increase };

    /// <summary>A valid, unique ISBN-13 for test data (978 + 9 digits + check digit).</summary>
    protected static string MakeIsbn13(int n)
    {
        var body = "978" + n.ToString("D9");
        var sum = body.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum();
        return body + (10 - sum % 10) % 10;
    }

    protected string NextIsbn() => MakeIsbn13(Store.Books.Count + 1);

    /// <summary>Adds books titled "Knjiga 001", "Knjiga 002", ... so their order is easy to predict.</summary>
    protected async Task SeedBooks(int count, string titlePrefix = "Knjiga", string? genre = "Roman")
    {
        for (var i = 1; i <= count; i++)
            await AddBook(Input($"{titlePrefix} {i:D3}", "Avtor Testni", NextIsbn(), genre, 2000));
    }

    protected async Task<int> AddBook(AddBookInput? input = null)
    {
        var result = await Service.AddAsync(input ?? Input());
        Assert.AreEqual(ResultStatus.Created, result.Status);
        return result.Book!.Id;
    }

    /// <summary>Adds a book with this many copies (the second add of the same ISBN raises the copy count).</summary>
    protected async Task<int> AddBookWithCopies(int copies, string title = "Alamut")
    {
        var isbn = NextIsbn();
        var id = await AddBook(Input(title, "Avtor Testni", isbn, "Roman", 2000));
        for (var i = 1; i < copies; i++)
        {
            var more = await Service.AddAsync(Input(title, "Avtor Testni", isbn, "Roman", 2000, increase: true));
            Assert.AreEqual("copies_increased", more.Code);
        }
        return id;
    }

    /// <summary>Makes a login account known to the fake store, so its name and email can be shown.</summary>
    protected void Member(string userId, string name, string? number = null) =>
        Store.Users[userId] = new UserInfo(userId, $"{userId}@example.com", name, number);

    protected async Task Borrow(int bookId, string userId)
    {
        var result = await Service.BorrowAsync(bookId, userId);
        Assert.AreEqual(ResultStatus.Ok, result.Status, result.Message);
    }

    protected async Task Reserve(int bookId, string userId)
    {
        var result = await Service.ReserveAsync(bookId, userId);
        Assert.AreEqual(ResultStatus.Ok, result.Status, result.Message);
    }
}
