namespace RealLibrarbyPoject.Services;

public record UserRoleInfo(string UserId, string? Email, string Role);

public interface IRoleAdminStore
{
    /// <summary>The names of the roles that exist in the database.</summary>
    Task<List<string>> RoleNamesAsync();

    /// <summary>Users with their highest role. emailContains is lower case, or null for everybody.</summary>
    Task<List<UserRoleInfo>> ListUsersAsync(string? emailContains);

    /// <summary>Returns null if there is no such user.</summary>
    Task<UserRoleInfo?> FindUserAsync(string userId);

    /// <summary>Makes this the user's role. Administrator also gets Librarian; other roles are removed.</summary>
    Task SetRoleAsync(string userId, string role);
}