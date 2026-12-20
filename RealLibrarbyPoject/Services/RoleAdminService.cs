using RealLibrarbyPoject.Data;

namespace RealLibrarbyPoject.Services;

public record RoleChangeResult(ResultStatus Status, string Code, string Message, UserRoleInfo? User = null);

public class RoleAdminService
{
    private readonly IRoleAdminStore _store;

    public RoleAdminService(IRoleAdminStore store)
    {
        _store = store;
    }

    public Task<List<string>> RolesAsync() => _store.RoleNamesAsync();

    public Task<List<UserRoleInfo>> ListUsersAsync(string? email) =>
        _store.ListUsersAsync(string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant());

    public async Task<RoleChangeResult> ChangeRoleAsync(string actingUserId, string targetUserId, string? role)
    {
        var wanted = Roles.All.FirstOrDefault(r =>
            string.Equals(r, role?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (wanted == null)
            return new RoleChangeResult(ResultStatus.Invalid, "invalid_role",
                $"The role must be one of: {string.Join(", ", Roles.All)}.");

        var target = await _store.FindUserAsync(targetUserId);
        if (target == null)
            return new RoleChangeResult(ResultStatus.NotFound, "user_not_found", "There is no user with this id.");

        if (targetUserId == actingUserId)
            return new RoleChangeResult(ResultStatus.Conflict, "cannot_change_own_role",
                "You cannot change your own role.");

        if (target.Role == wanted)
            return new RoleChangeResult(ResultStatus.Ok, "role_unchanged", "The user already has this role.", target);

        await _store.SetRoleAsync(targetUserId, wanted);
        return new RoleChangeResult(ResultStatus.Ok, "role_changed", $"The role is now {wanted}.",
            target with { Role = wanted });
    }
}