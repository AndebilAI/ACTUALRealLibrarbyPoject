using Microsoft.AspNetCore.Identity;

namespace RealLibrarbyPoject.Data;

public static class Roles
{
    public const string Librarian = "Librarian";
}

public static class LibrarianSeeder
{
    /// <summary>Creates the librarian account from the Librarian:Email and Librarian:Password settings.</summary>
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        var email = config["Librarian:Email"];
        var password = config["Librarian:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        if (!await roles.RoleExistsAsync(Roles.Librarian))
            await roles.CreateAsync(new IdentityRole(Roles.Librarian));

        var user = await users.FindByEmailAsync(email);
        if (user == null)
        {
            user = new IdentityUser { UserName = email, Email = email };
            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                logger.LogWarning("Librarian account not created: {Errors}",
                    string.Join(" ", result.Errors.Select(e => e.Description)));
                return;
            }
        }
        else if (!await users.CheckPasswordAsync(user, password))
        {
            // Someone else may have registered this address first, so do not give them the role.
            logger.LogWarning("Librarian role not assigned: the existing account has a different password.");
            return;
        }

        if (!await users.IsInRoleAsync(user, Roles.Librarian))
            await users.AddToRoleAsync(user, Roles.Librarian);
    }
}
