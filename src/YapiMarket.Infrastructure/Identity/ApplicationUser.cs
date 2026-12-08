using Microsoft.AspNetCore.Identity;

namespace YapiMarket.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}
