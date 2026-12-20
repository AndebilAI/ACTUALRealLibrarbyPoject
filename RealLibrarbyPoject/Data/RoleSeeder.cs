using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace RealLibrarbyPoject.Data;

public static class RoleSeeder
{
    /// <summary>
    /// Creates the three roles, the administrator account (from the Admin:Email and Admin:Password
    /// settings, if both are set) and gives every user who has no role yet the Member role.
    /// Run it after LibrarianSeeder.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var db = scope.ServiceProvider.GetRequiredService<LibraryContext>();

        foreach (var role in Roles.All)
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        await SeedAdministratorAsync(users, config, logger);

        // Members created before roles existed (and self-registered users) have no role yet.
        var withoutRole = await db.Users
            .Where(u => !db.UserRoles.Any(ur => ur.UserId == u.Id))
            .ToListAsync();
        foreach (var user in withoutRole)
            await users.AddToRoleAsync(user, Roles.Member);
    }

    private static async Task SeedAdministratorAsync(UserManager<IdentityUser> users, IConfiguration config, ILogger logger)
    {
        var email = config["Admin:Email"];
        var password = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var user = await users.FindByEmailAsync(email);
        if (user == null)
        {
            user = new IdentityUser { UserName = email, Email = email };
            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                logger.LogWarning("Administrator account not created: {Errors}",
                    string.Join(" ", result.Errors.Select(e => e.Description)));
                return;
            }
        }
        else if (!await users.CheckPasswordAsync(user, password))
        {
            // Someone else may have registered this address first, so do not give them the role.
            logger.LogWarning("Administrator role not assigned: the existing account has a different password.");
            return;
        }

        // The administrator is also a librarian, so every librarian feature works for them.
        foreach (var role in new[] { Roles.Administrator, Roles.Librarian })
            if (!await users.IsInRoleAsync(user, role))
                await users.AddToRoleAsync(user, role);
    }
}