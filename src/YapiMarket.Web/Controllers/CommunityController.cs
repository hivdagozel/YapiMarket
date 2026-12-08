using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YapiMarket.Application.Catalog;

namespace YapiMarket.Web.Controllers;

[Authorize, AutoValidateAntiforgeryToken]
public class CommunityController(ICommunityService community) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public async Task<IActionResult> Favorites() => View(await community.FavoritesAsync(UserId));
    [HttpPost]
    public async Task<IActionResult> Favorite(int productId, bool saved)
    {
        try { await community.SetFavoriteAsync(UserId, productId, saved); }
        catch (DbUpdateException) { TempData["CommunityMessage"] = "Favori kaydı zaten güncellenmiş olabilir. Yeniden kontrol edin."; }
        return RedirectToAction("Details", "Products", new { id = productId });
    }
    [HttpPost]
    public async Task<IActionResult> Review(int productId, int rating, string? comment)
    {
        try { await community.SaveReviewAsync(UserId, productId, rating, comment ?? ""); TempData["CommunityMessage"] = "Yorumunuz kaydedildi. Aynı ürüne tekrar yazarsanız önceki yorumunuz güncellenir."; }
        catch (ArgumentException ex) { TempData["CommunityMessage"] = ex.Message; }
        catch (DbUpdateException) { TempData["CommunityMessage"] = "Yorum kaydedilemedi. Yeniden deneyin."; }
        return RedirectToAction("Details", "Products", new { id = productId });
    }
}
