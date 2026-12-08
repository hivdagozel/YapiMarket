using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YapiMarket.Application.Cart;
using YapiMarket.Web.Models;
using YapiMarket.Application.Orders;

namespace YapiMarket.Web.Controllers;

[AutoValidateAntiforgeryToken]
public class CartController(ICartService cart, CartIdentity identity, CouponPricingService coupons) : Controller
{
    private string UserId => identity.Resolve();

    [HttpGet]
    public Task<IActionResult> Index() => Handle(async () =>
    {
        var snapshot = await cart.GetAsync(UserId);
        var code = Request.Cookies["YapiMarket.Coupon"];
        var quote = await coupons.QuoteAsync(code, snapshot.Total, DateTime.UtcNow);
        return View(snapshot with { CouponCode = quote.Valid ? code : null, Discount = quote.Valid ? quote.Discount : 0 });
    });

    [HttpPost]
    public Task<IActionResult> ApplyCoupon(string? code) => Handle(async () =>
    {
        var snapshot = await cart.GetAsync(UserId);
        var quote = await coupons.QuoteAsync(code, snapshot.Total, DateTime.UtcNow);
        if (quote.Valid && !string.IsNullOrWhiteSpace(code) && code.Length <= 30)
        {
            Response.Cookies.Append("YapiMarket.Coupon", code.Trim().ToUpperInvariant(), new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = Request.IsHttps, MaxAge = TimeSpan.FromDays(7) });
            TempData["CartSuccess"] = "Kupon uygulandı; kullanım limiti sipariş sırasında tekrar kontrol edilir.";
        }
        else
        {
            Response.Cookies.Delete("YapiMarket.Coupon");
            TempData["CartError"] = quote.Error ?? "Kupon kaldırıldı.";
        }
        return RedirectToAction(nameof(Index));
    });

    [HttpPost]
    public Task<IActionResult> Add(int productId, string? quantity, string? returnUrl)
        => Handle(async () =>
        {
            var result = Parse(quantity, out var amount)
                ? await cart.AddAsync(UserId, productId, amount) : new CartResult(false, "Geçerli bir miktar girin.");
            TempData[result.Succeeded ? "CartSuccess" : "CartError"] = result.Message;
            return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Index));
        });

    [HttpPost]
    public Task<IActionResult> Update(int productId, string? quantity) => Handle(async () =>
    {
        var result = Parse(quantity, out var amount)
            ? await cart.UpdateAsync(UserId, productId, amount) : new CartResult(false, "Geçerli bir miktar girin.");
        TempData[result.Succeeded ? "CartSuccess" : "CartError"] = result.Message;
        return RedirectToAction(nameof(Index));
    });

    [HttpPost]
    public Task<IActionResult> Remove(int productId) => Handle(async () =>
    {
        await cart.RemoveAsync(UserId, productId);
        TempData["CartSuccess"] = "Ürün sepetten kaldırıldı.";
        return RedirectToAction(nameof(Index));
    });

    private async Task<IActionResult> Handle(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (CartUnavailableException)
        {
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return View("Unavailable");
        }
    }

    private static bool Parse(string? value, out decimal amount) =>
        decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount);
}
