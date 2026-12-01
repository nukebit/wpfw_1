using Microsoft.AspNetCore.Identity;
using PortfolioApi.Data;

namespace PortfolioApi.Security;

internal static class DevelopmentAdmin
{
    public static async Task InitializeAsync(
        IConfigurationSection settings, IServiceProvider services, PortfolioDbContext context)
    {
        var email = settings["Email"]?.Trim();
        var password = settings["Password"];

        if (email is null && password is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Configure both DevelopmentAdmin:Email and DevelopmentAdmin:Password.");
        }

        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        await using var transaction = await context.Database.BeginTransactionAsync();
        var user = await users.FindByEmailAsync(email);

        if (user is null)
        {
            user = new IdentityUser { Email = email, UserName = email };
            EnsureSucceeded(await users.CreateAsync(user, password));
        }
        else if (await users.IsInRoleAsync(user, PortfolioRoles.Admin))
        {
            return;
        }
        else if (!await users.CheckPasswordAsync(user, password))
        {
            throw new InvalidOperationException(
                "The configured development admin email already exists. Supply that account's current password to grant the Admin role.");
        }

        EnsureSucceeded(await users.AddToRoleAsync(user, PortfolioRoles.Admin));
        await transaction.CommitAsync();
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not set up the development admin: " + string.Join(", ", result.Errors.Select(error => error.Code)));
        }
    }
}
