using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YapiMarket.Application.Addresses;
using YapiMarket.Application.Cart;
using YapiMarket.Application.Orders;
using YapiMarket.Web.Models;

namespace YapiMarket.Web.Controllers;

[Authorize, AutoValidateAntiforgeryToken]
public class OrdersController(IOrderService orders, ICartService cart, IAddressService addresses) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public async Task<IActionResult> Index() => View(await orders.GetMineAsync(UserId));
    [HttpGet]
    public async Task<IActionResult> Checkout() => await CheckoutForm(new() { CouponCode = Request.Cookies["YapiMarket.Coupon"] });
    [HttpPost]
    public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        if (!ModelState.IsValid) return await CheckoutForm(model);
        try
        {
            var result = await orders.CreateAsync(UserId, model.AddressId, model.CouponCode, model.RequestId);
            if (result.OrderId.HasValue) return RedirectToAction(nameof(Details), new { id = result.OrderId });
            ModelState.AddModelError("", result.Error!);
        }
        catch (CartUnavailableException) { ModelState.AddModelError("", "Sepet servisine ulaşılamıyor. Tekrar deneyin."); }
        catch (DbUpdateConcurrencyException) { ModelState.AddModelError("", "Stok değişti. Tekrar kontrol ederek deneyin."); }
        return await CheckoutForm(model);
    }
    public async Task<IActionResult> Details(Guid id)
    {
        var order = await orders.GetAsync(UserId, id);
        return order is null ? NotFound() : View(order);
    }
    [HttpGet]
    public async Task<IActionResult> Status(Guid id)
    {
        var order = await orders.GetAsync(UserId, id);
        return order is null ? NotFound() : Json(new { status = order.Status.ToString() });
    }
    [HttpPost]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var error = await orders.CancelAsync(UserId, id);
        TempData[error is null ? "OrderSuccess" : "OrderError"] = error ?? "Sipariş iptal edildi; varsa ödeme iadesi simüle edildi.";
        return RedirectToAction(nameof(Details), new { id });
    }
    private async Task<IActionResult> CheckoutForm(CheckoutViewModel model)
    {
        try { model.Cart = await cart.GetAsync(UserId); }
        catch (CartUnavailableException) { Response.StatusCode = 503; return View("~/Views/Cart/Unavailable.cshtml"); }
        model.Addresses = await addresses.GetAllAsync(UserId);
        return View("Checkout", model);
    }
}
