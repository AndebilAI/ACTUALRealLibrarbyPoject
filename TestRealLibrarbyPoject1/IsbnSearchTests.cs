using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>US-11 Iskanje po ISBN</summary>
[TestClass]
public sealed class IsbnSearchTests : BookTestBase
{
    private const string IsbnWithX10 = "080442957X";
    private const string IsbnWithX13 = "9780804429573";   // same edition

    private async Task<int> SeedCatalogue()
    {
        await AddBook(Input("Druga knjiga", "Drugi avtor", OtherIsbn));
        var id = await AddBook(Input("Prva knjiga", "Prvi avtor", Isbn13));
        await AddBook(Input("Tretja knjiga", "Tretji avtor", IsbnWithX10));
        return id;
    }

    [TestMethod]
    public async Task Isbn13_ReturnsExactlyOneBook()
    {
        var id = await SeedCatalogue();

        var result = await Service.FindByIsbnAsync(Isbn13);

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual(id, result.Book!.Id);
        Assert.AreEqual("Prva knjiga", result.Book.Title);
    }

    [TestMethod]
    public async Task Isbn10_ReturnsTheSameBookAsIsbn13()
    {
        var id = await SeedCatalogue();

        var result = await Service.FindByIsbnAsync(Isbn10);

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual(id, result.Book!.Id);
    }

    [TestMethod]
    [DataRow(IsbnWithX10)]
    [DataRow(IsbnWithX13)]
    public async Task BookSavedWithIsbn10_IsFoundByEitherForm(string search)
    {
        await SeedCatalogue();

        var result = await Service.FindByIsbnAsync(search);

        Assert.AreEqual("Tretja knjiga", result.Book!.Title);
    }

    [TestMethod]
    public async Task UnknownIsbn_SaysNoBookWasFound()
    {
        await SeedCatalogue();

        var result = await Service.FindByIsbnAsync(MakeIsbn13(123));

        Assert.AreEqual(ResultStatus.NotFound, result.Status);
        Assert.AreEqual("isbn_not_found", result.Code);
        StringAssert.Contains(result.Message, MakeIsbn13(123));
        StringAssert.Contains(result.Message, "was found");
        Assert.IsNull(result.Book);
    }

    [TestMethod]
    public async Task DeletedBook_IsNotFoundByIsbn()
    {
        var id = await SeedCatalogue();
        await Service.DeleteAsync(id, confirmed: true);

        var result = await Service.FindByIsbnAsync(Isbn13);

        Assert.AreEqual("isbn_not_found", result.Code);
    }

    [TestMethod]
    [DataRow("0306406153")]       // ISBN-10, last digit wrong
    [DataRow("9780306406158")]    // ISBN-13, last digit wrong
    [DataRow("0306406162")]       // ISBN-10, two digits swapped
    [DataRow("080442957Y")]       // not a valid last character for ISBN-10
    public async Task WrongCheckDigit_IsRejectedWithClearMessage(string isbn)
    {
        await SeedCatalogue();

        var result = await Service.FindByIsbnAsync(isbn);

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.IsTrue(result.Code is "isbn_check_digit" or "isbn_invalid");
        Assert.IsTrue(result.Errors!.ContainsKey("isbn"));
        Assert.IsNull(result.Book);
    }

    [TestMethod]
    [DataRow("0306406153")]
    [DataRow("9780306406158")]
    public async Task WrongCheckDigit_MessageNamesTheCheckDigit(string isbn)
    {
        var result = await Service.FindByIsbnAsync(isbn);

        Assert.AreEqual("isbn_check_digit", result.Code);
        StringAssert.Contains(result.Message, "check digit");
    }

    [TestMethod]
    [DataRow("12345")]                 // too short
    [DataRow("123456789")]             // 9 digits
    [DataRow("03064061521")]           // 11 digits
    [DataRow("978030640615")]          // 12 digits
    [DataRow("97803064061570")]        // 14 digits
    [DataRow("abcdefghij")]            // letters, 10 long
    [DataRow("978030640615X")]         // X is only allowed at the end of an ISBN-10
    [DataRow("03064X6152")]            // X in the middle
    [DataRow("97803064O6157")]         // letter O instead of zero
    [DataRow("9770306406158")]         // 13 digits with a correct sum, but not an ISBN prefix
    [DataRow("978-0-306-40615-7!")]    // stray character
    [DataRow("978/0306406157")]        // wrong separator
    [DataRow("٩٧٨٠٣٠٦٤٠٦١٥٧")]         // non-Latin digits
    public async Task InvalidLengthOrCharacters_AreRejectedWithClearMessage(string isbn)
    {
        var result = await Service.FindByIsbnAsync(isbn);

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual("isbn_invalid", result.Code);
        StringAssert.Contains(result.Message, "10 or 13 digits");
        Assert.IsNull(result.Book);
    }

    [TestMethod]
    [DataRow("978-0-306-40615-7")]
    [DataRow("978 0 306 40615 7")]
    [DataRow("978-0 306-40615 7")]
    [DataRow("0-306-40615-2")]
    [DataRow("0 306 40615 2")]
    [DataRow("  978-0306406157  ")]
    public async Task IsbnWithHyphensAndSpaces_FindsTheBook(string isbn)
    {
        var id = await SeedCatalogue();

        var result = await Service.FindByIsbnAsync(isbn);

        Assert.AreEqual(id, result.Book!.Id);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("---")]
    public async Task EmptyInput_IsRejectedAsRequired(string? isbn)
    {
        await SeedCatalogue();

        var result = await Service.FindByIsbnAsync(isbn);

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual("isbn_required", result.Code);
        Assert.AreEqual("ISBN is required.", result.Message);
    }

    // Typed or scanned input: stray whitespace, a line break from Enter, lowercase x, pasted typographic dashes.
    [TestMethod]
    [DataRow("9780306406157\n")]
    [DataRow("9780306406157\r\n")]
    [DataRow("\t9780306406157\t")]
    [DataRow(" 9780306406157 ")]
    [DataRow("978\u20130\u2013306\u201340615\u20137")]   // en dashes
    [DataRow("978\u20100\u2010306\u201040615\u20107")]   // unicode hyphens
    [DataRow("978\u00A00306406157")]                    // non-breaking space
    public async Task TypedInputQuirks_FindTheBook(string isbn)
    {
        var id = await SeedCatalogue();

        var result = await Service.FindByIsbnAsync(isbn);

        Assert.AreEqual(id, result.Book!.Id);
    }

    [TestMethod]
    [DataRow("080442957x")]
    [DataRow("0-8044-2957-x\n")]
    public async Task LowercaseXInIsbn10_FindsTheBook(string isbn)
    {
        await SeedCatalogue();

        var result = await Service.FindByIsbnAsync(isbn);

        Assert.AreEqual("Tretja knjiga", result.Book!.Title);
    }

    [TestMethod]
    public async Task Isbn_ShownInResponse_IsWithoutSeparators()
    {
        await SeedCatalogue();

        var result = await Service.FindByIsbnAsync("978-0-306-40615-7");

        Assert.AreEqual(Isbn13, result.Book!.Isbn);
    }
}
