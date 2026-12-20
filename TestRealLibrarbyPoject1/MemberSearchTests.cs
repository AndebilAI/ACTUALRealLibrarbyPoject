using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

[TestClass]
public class MemberSearchTests
{
    private readonly FakeMemberSearchStore _store = new();
    private readonly MemberSearchService _service;

    public MemberSearchTests()
    {
        _service = new MemberSearchService(_store);
        _store.Members.Add(new MemberSummary(1, "M-000001", "Jan", "Novak", "jan.novak@example.com", null));
        _store.Members.Add(new MemberSummary(2, "M-000002", "Jan", "Kos", "jan.kos+books@example.com", "040 123 456"));
        _store.Members.Add(new MemberSummary(3, "M-000003", "Ana", "Novak", "ana@example.com", null));
    }

    [TestMethod]
    public async Task Search_MatchingWord_ReturnsTheMembers()
    {
        var result = await _service.SearchAsync("novak");

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual("members_found", result.Code);
        Assert.AreEqual("2 member(s) found.", result.Message);
        Assert.AreEqual(2, result.Members.Count);
    }

    [TestMethod]
    public async Task Search_NoMatches_ReturnsClearMessageAndEmptyList()
    {
        var result = await _service.SearchAsync("zzzz");

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual("no_members_found", result.Code);
        Assert.AreEqual("No members found.", result.Message);
        Assert.AreEqual(0, result.Members.Count);
    }

    [TestMethod]
    [DataRow((string?)null)]
    [DataRow("")]
    [DataRow("   ")]
    public async Task Search_EmptyText_ListsEveryone(string? search)
    {
        var result = await _service.SearchAsync(search);

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual(3, result.Members.Count);
        Assert.AreEqual(0, _store.Calls[0].Count);
    }

    [TestMethod]
    public async Task Search_TextIsSplitIntoLowerCaseWords()
    {
        await _service.SearchAsync("  JAN   Nov ");

        CollectionAssert.AreEqual(new[] { "jan", "nov" }, _store.Calls[0].ToList());
    }

    [TestMethod]
    public async Task Search_AllWordsMustMatch()
    {
        var result = await _service.SearchAsync("Jan Novak");

        Assert.AreEqual(1, result.Members.Count);
        Assert.AreEqual(1, result.Members[0].Id);
    }

    [TestMethod]
    public async Task Search_SpecialCharactersAreKeptAsText()
    {
        var result = await _service.SearchAsync("jan.kos+books@example.com");

        CollectionAssert.AreEqual(new[] { "jan.kos+books@example.com" }, _store.Calls[0].ToList());
        Assert.AreEqual(1, result.Members.Count);
        Assert.AreEqual(2, result.Members[0].Id);
    }

    [TestMethod]
    public async Task Search_TooLong_IsRejectedWithoutAskingTheStore()
    {
        var result = await _service.SearchAsync(new string('a', MemberSearchService.MaxSearchLength + 1));

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual("validation_failed", result.Code);
        Assert.AreEqual(0, _store.Calls.Count);
    }

    [TestMethod]
    public async Task Search_ExactlyMaximumLength_IsAccepted()
    {
        var result = await _service.SearchAsync(new string('a', MemberSearchService.MaxSearchLength));

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual(1, _store.Calls.Count);
    }
}