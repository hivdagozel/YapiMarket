using System.Security.Claims;
using Microsoft.AspNetCore.DataProtection;
using YapiMarket.Application.Cart;

namespace YapiMarket.Web.Models;

public class CartIdentity(IHttpContextAccessor accessor, IDataProtectionProvider protection)
{
    private const string CookieName = "YapiMarket.Guest";
    private readonly IDataProtector protector = protection.CreateProtector("YapiMarket.GuestCart.v1");
    private string? guest;
    public string Resolve() => accessor.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Guest(true)!;
    public string? Guest(bool create)
    {
        if (guest is not null) return guest;
        var context = accessor.HttpContext!;
        if (context.Request.Cookies.TryGetValue(CookieName, out var value))
        {
            try { if (Guid.TryParseExact(protector.Unprotect(value), "N", out var id)) return guest = "guest-" + id.ToString("N"); }
            catch (System.Security.Cryptography.CryptographicException) { }
        }
        if (!create) return null;
        var key = Guid.NewGuid().ToString("N");
        context.Response.Cookies.Append(CookieName, protector.Protect(key), new CookieOptions
        { HttpOnly = true, IsEssential = true, SameSite = SameSiteMode.Lax, Secure = context.Request.IsHttps, MaxAge = TimeSpan.FromDays(7) });
        return guest = "guest-" + key;
    }
    public void Clear() => accessor.HttpContext!.Response.Cookies.Delete(CookieName);
}

public class GuestCartMergeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, CartIdentity identity, ICartService cart, ILogger<GuestCartMergeMiddleware> logger)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var source = identity.Guest(false);
        if (userId is not null && source is not null)
        {
            try { if (await cart.MergeAsync(source, userId)) identity.Clear(); }
            catch (CartUnavailableException) { logger.LogWarning("Misafir sepeti aktarımı Redis yeniden bağlandığında denenecek."); }
        }
        await next(context);
    }
}
