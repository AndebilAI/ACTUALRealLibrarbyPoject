using RealLibrarbyPoject.Data;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

[TestClass]
public class RoleAdminTests
{
    private readonly FakeRoleAdminStore _store = new();
    private readonly RoleAdminService _service;

    public RoleAdminTests()
    {
        _service = new RoleAdminService(_store);
        _store.Users["admin-1"] = new UserRoleInfo("admin-1", "admin@example.com", Roles.Administrator);
        _store.Users["user-1"] = new UserRoleInfo("user-1", "ana@example.com", Roles.Member);
        _store.Users["user-2"] = new UserRoleInfo("user-2", "jan@example.com", Roles.Librarian);
    }

    [TestMethod]
    public async Task ChangeRole_ToLibrarian_IsSaved()
    {
        var result = await _service.ChangeRoleAsync("admin-1", "user-1", "Librarian");

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual("role_changed", result.Code);
        Assert.AreEqual(Roles.Librarian, result.User!.Role);
        Assert.AreEqual(1, _store.RoleChanges.Count);
        Assert.AreEqual(("user-1", Roles.Librarian), _store.RoleChanges[0]);
    }

    [TestMethod]
    [DataRow("  librarian ", "Librarian")]
    [DataRow("MEMBER", "Member")]
    [DataRow("administrator", "Administrator")]
    public async Task ChangeRole_NameIgnoresLetterCaseAndSpaces(string input, string expected)
    {
        var result = await _service.ChangeRoleAsync("admin-1", "user-2", input);

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual(expected, _store.Users["user-2"].Role);
    }

    [TestMethod]
    [DataRow((string?)null)]
    [DataRow("")]
    [DataRow("Superuser")]
    [DataRow("Admin")]
    public async Task ChangeRole_InvalidRole_IsRefused(string? role)
    {
        var result = await _service.ChangeRoleAsync("admin-1", "user-1", role);

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual("invalid_role", result.Code);
        Assert.AreEqual(0, _store.RoleChanges.Count);
    }

    [TestMethod]
    public async Task ChangeRole_UnknownUser_IsNotFound()
    {
        var result = await _service.ChangeRoleAsync("admin-1", "nobody", "Librarian");

        Assert.AreEqual(ResultStatus.NotFound, result.Status);
        Assert.AreEqual("user_not_found", result.Code);
        Assert.AreEqual(0, _store.RoleChanges.Count);
    }

    [TestMethod]
    public async Task ChangeRole_InvalidRoleIsReportedBeforeUnknownUser()
    {
        var result = await _service.ChangeRoleAsync("admin-1", "nobody", "Superuser");

        Assert.AreEqual("invalid_role", result.Code);
    }

    [TestMethod]
    public async Task ChangeRole_OwnRole_IsRefused()
    {
        var result = await _service.ChangeRoleAsync("admin-1", "admin-1", "Member");

        Assert.AreEqual(ResultStatus.Conflict, result.Status);
        Assert.AreEqual("cannot_change_own_role", result.Code);
        Assert.AreEqual(0, _store.RoleChanges.Count);
        Assert.AreEqual(Roles.Administrator, _store.Users["admin-1"].Role);
    }

    [TestMethod]
    public async Task ChangeRole_SameRole_ChangesNothing()
    {
        var result = await _service.ChangeRoleAsync("admin-1", "user-2", "Librarian");

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual("role_unchanged", result.Code);
        Assert.AreEqual(0, _store.RoleChanges.Count);
    }

    [TestMethod]
    public async Task ListUsers_EmailFilterIgnoresLetterCase()
    {
        var users = await _service.ListUsersAsync("ANA@");

        Assert.AreEqual(1, users.Count);
        Assert.AreEqual("user-1", users[0].UserId);
    }

    [TestMethod]
    [DataRow((string?)null)]
    [DataRow("")]
    [DataRow("   ")]
    public async Task ListUsers_WithoutFilter_ReturnsEveryone(string? email)
    {
        var users = await _service.ListUsersAsync(email);

        Assert.AreEqual(3, users.Count);
    }

    [TestMethod]
    public void Roles_AllContainsTheThreeRoles()
    {
        CollectionAssert.AreEquivalent(new[] { "Administrator", "Librarian", "Member" }, Roles.All);
    }

    [TestMethod]
    public void Roles_Highest_PicksTheMostPowerfulRole()
    {
        Assert.AreEqual(Roles.Member, Roles.Highest(new string[0]));
        Assert.AreEqual(Roles.Member, Roles.Highest(new[] { Roles.Member }));
        Assert.AreEqual(Roles.Librarian, Roles.Highest(new[] { Roles.Member, Roles.Librarian }));
        Assert.AreEqual(Roles.Administrator, Roles.Highest(new[] { Roles.Librarian, Roles.Administrator }));
    }
}