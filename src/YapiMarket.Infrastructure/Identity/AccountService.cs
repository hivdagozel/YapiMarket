using Microsoft.AspNetCore.Identity;
using YapiMarket.Application.Accounts;
using YapiMarket.Infrastructure.Persistence;

namespace YapiMarket.Infrastructure.Identity;

public sealed class AccountService(UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn, YapiMarketDbContext db) : IAccountService
{
    public async Task<AccountResult> RegisterAsync(string fullName, string email, string password)
    {
        var user = new ApplicationUser { FullName = fullName.Trim(), Email = email.Trim(), UserName = email.Trim() };
        await using var transaction = await db.Database.BeginTransactionAsync();
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            return Failed(result);
        result = await users.AddToRoleAsync(user, AppRoles.Customer);
        if (!result.Succeeded)
            return Failed(result);
        await transaction.CommitAsync();
        await signIn.SignInAsync(user, isPersistent: false);
        return new(true, []);
    }

    public async Task<AccountResult> LoginAsync(string email, string password, bool rememberMe)
    {
        var result = await signIn.PasswordSignInAsync(email.Trim(), password, rememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
            return new(true, []);
        return new(false, [result.IsLockedOut
            ? "Çok fazla hatalı deneme yapıldı. Beş dakika sonra tekrar deneyin."
            : "E-posta veya şifre hatalı."]);
    }

    public Task LogoutAsync() => signIn.SignOutAsync();

    public async Task<AccountProfile?> GetProfileAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        return user is null ? null : new(user.FullName, user.Email!, (await users.GetRolesAsync(user)).ToArray());
    }

    public async Task<AccountResult> UpdateProfileAsync(string userId, string fullName)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null)
            return new(false, ["Hesap bulunamadı."]);
        user.FullName = fullName.Trim();
        var result = await users.UpdateAsync(user);
        return result.Succeeded ? new(true, []) : Failed(result);
    }

    private static AccountResult Failed(IdentityResult result) => new(false,
        result.Errors.Select(error => error.Code switch
        {
            "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresi kullanılamıyor.",
            "PasswordTooShort" => "Şifre en az 8 karakter olmalıdır.",
            "PasswordRequiresUpper" => "Şifre en az bir büyük harf içermelidir.",
            "PasswordRequiresLower" => "Şifre en az bir küçük harf içermelidir.",
            "PasswordRequiresDigit" => "Şifre en az bir rakam içermelidir.",
            "InvalidEmail" or "InvalidUserName" => "Geçerli bir e-posta adresi girin.",
            _ => "İşlem tamamlanamadı. Bilgilerinizi kontrol edip tekrar deneyin."
        }).Distinct().ToArray());
}
