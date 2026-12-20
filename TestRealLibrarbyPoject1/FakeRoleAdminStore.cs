using RealLibrarbyPoject.Data;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>In-memory stand-in for the role administration store.</summary>
public class FakeRoleAdminStore : IRoleAdminStore
{
    public Dictionary<string, UserRoleInfo> Users { get; } = new();
    public List<(string UserId, string Role)> RoleChanges { get; } = new();

    public Task<List<string>> RoleNamesAsync() => Task.FromResult(Roles.All.OrderBy(r => r).ToList());

    public Task<List<UserRoleInfo>> ListUsersAsync(string? emailContains) =>
        Task.FromResult(Users.Values
            .Where(u => emailContains == null || (u.Email ?? "").ToLower().Contains(emailContains))
            .OrderBy(u => u.Email)
            .ToList());

    public Task<UserRoleInfo?> FindUserAsync(string userId) =>
        Task.FromResult<UserRoleInfo?>(Users.TryGetValue(userId, out var user) ? user : null);

    public Task SetRoleAsync(string userId, string role)
    {
        RoleChanges.Add((userId, role));
        Users[userId] = Users[userId] with { Role = role };
        return Task.CompletedTask;
    }
}