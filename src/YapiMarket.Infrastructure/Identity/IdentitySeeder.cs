using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using YapiMarket.Application.Accounts;

namespace YapiMarket.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(RoleManager<IdentityRole> roles, UserManager<ApplicationUser> users,
        IConfiguration configuration, bool isDevelopment)
    {
        foreach (var name in new[] { AppRoles.Customer, AppRoles.Admin })
        {
            if (!await roles.RoleExistsAsync(name))
                EnsureSucceeded(await roles.CreateAsync(new IdentityRole(name)));
        }

        if (!isDevelopment)
            return;
        var email = configuration["DevelopmentAdmin:Email"];
        var password = configuration["DevelopmentAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, FullName = "Geliştirme Yöneticisi" };
            EnsureSucceeded(await users.CreateAsync(user, password));
            EnsureSucceeded(await users.AddToRoleAsync(user, AppRoles.Admin));
        }
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("Identity başlangıç ayarları oluşturulamadı: " + string.Join(", ", result.Errors.Select(x => x.Code)));
    }
}
