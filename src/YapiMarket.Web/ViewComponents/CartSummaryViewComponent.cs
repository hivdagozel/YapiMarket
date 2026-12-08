using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using YapiMarket.Application.Cart;
using YapiMarket.Web.Models;

namespace YapiMarket.Web.ViewComponents;

public class CartSummaryViewComponent(ICartService cart, CartIdentity identity) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        try { return View((int?)await cart.CountAsync(identity.Resolve())); }
        catch (CartUnavailableException) { return View((int?)null); }
    }
}
