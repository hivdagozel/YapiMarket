using Microsoft.AspNetCore.Mvc;
using YapiMarket.Application.Catalog;
using System.Security.Claims;

namespace YapiMarket.Web.Controllers;

public class ProductsController(ICatalogService catalog, ICommunityService community) : Controller
{
    public async Task<IActionResult> Index([FromQuery] CatalogFilter filter, CancellationToken cancellationToken)
    {
        if (filter.MinPrice < 0 || filter.MaxPrice < 0)
            ModelState.AddModelError(string.Empty, "Fiyat sıfırdan küçük olamaz.");
        if (filter.MinPrice.HasValue && filter.MaxPrice.HasValue && filter.MinPrice > filter.MaxPrice)
            ModelState.AddModelError(string.Empty, "En düşük fiyat, en yüksek fiyattan büyük olamaz.");
        if (filter.Search?.Length > 100)
            ModelState.AddModelError(string.Empty, "Arama metni en fazla 100 karakter olabilir.");
        if (filter.Brand?.Length > 100)
            ModelState.AddModelError(string.Empty, "Marka en fazla 100 karakter olabilir.");
        if (filter.PaintType?.Length > 60)
            ModelState.AddModelError(string.Empty, "Ürün türü en fazla 60 karakter olabilir.");
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            var empty = new CatalogPage([], await catalog.GetCategoriesAsync(cancellationToken), filter, 0, 12);
            return View(empty);
        }
        return View(await catalog.GetPageAsync(filter, cancellationToken));
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var details = await catalog.GetDetailsAsync(id, cancellationToken);
        if (details is not null)
        {
            ViewBag.Reviews = await community.ReviewsAsync(id);
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            ViewBag.IsFavorite = userId is not null && await community.IsFavoriteAsync(userId, id);
        }
        return details is null ? NotFound("Ürün bulunamadı.") : View(details);
    }
    public async Task<IActionResult> Stock(int id, CancellationToken cancellationToken)
    {
        var details = await catalog.GetDetailsAsync(id, cancellationToken);
        return Json(new { quantity = details?.Product.StockQuantity ?? 0 });
    }
}
