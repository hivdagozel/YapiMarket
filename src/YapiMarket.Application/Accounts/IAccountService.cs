namespace YapiMarket.Application.Accounts;

public static class AppRoles
{
    public const string Customer = "Customer";
    public const string Admin = "Admin";
}

public sealed record AccountResult(bool Succeeded, IReadOnlyList<string> Errors);
public sealed record AccountProfile(string FullName, string Email, IReadOnlyList<string> Roles);

public interface IAccountService
{
    Task<AccountResult> RegisterAsync(string fullName, string email, string password);
    Task<AccountResult> LoginAsync(string email, string password, bool rememberMe);
    Task LogoutAsync();
    Task<AccountProfile?> GetProfileAsync(string userId);
    Task<AccountResult> UpdateProfileAsync(string userId, string fullName);
}
