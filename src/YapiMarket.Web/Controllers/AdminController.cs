using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YapiMarket.Application.Accounts;
using YapiMarket.Application.Catalog;
using YapiMarket.Application.Orders;
using YapiMarket.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace YapiMarket.Web.Controllers;

[Authorize(Roles = AppRoles.Admin), AutoValidateAntiforgeryToken]
public class AdminController(IAdminCatalog catalog, IOrderService orders, IWebHostEnvironment environment) : Controller
{
    public async Task<IActionResult> Index() => View(await catalog.DashboardAsync());
    public async Task<IActionResult> Products() => View(await catalog.ProductsAsync());
    public async Task<IActionResult> Categories() => View(await catalog.CategoriesAsync());
    public async Task<IActionResult> Orders() => View(await catalog.OrdersAsync());
    public async Task<IActionResult> OrdersTable() => PartialView("_Orders", await catalog.OrdersAsync());
    public async Task<IActionResult> Order(Guid id)
    {
        var order = await catalog.OrderAsync(id); return order is null ? NotFound() : View(order);
    }
    [HttpPost]
    public async Task<IActionResult> Status(Guid id, OrderStatus status)
    {
        var error = await orders.ChangeStatusAsync(id, status);
        TempData["AdminMessage"] = error ?? "Sipariş durumu güncellendi.";
        return RedirectToAction(nameof(Order), new { id });
    }
    [HttpGet]
    public async Task<IActionResult> Product(int id = 0)
    {
        var p = id == 0 ? null : await catalog.ProductAsync(id);
        if (id != 0 && p is null) return NotFound();
        return await ProductForm(p is null ? new() : new ProductEditor
        {
            Id = p.Id, Sku = p.Sku, Name = p.Name, Brand = p.Brand, Description = p.Description,
            Price = p.Price, StockQuantity = p.StockQuantity, LowStockThreshold = p.LowStockThreshold,
            CategoryId = p.CategoryId, Unit = p.Unit, IsActive = p.IsActive
        });
    }
    [HttpPost]
    public async Task<IActionResult> Product(ProductEditor input)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var error = await catalog.SaveProductAsync(input);
                if (error is null) return RedirectToAction(nameof(Products));
                ModelState.AddModelError("", error);
            }
            catch (DbUpdateConcurrencyException) { ModelState.AddModelError("", "Ürün başka bir işlemde değişti. Sayfayı yenileyip tekrar deneyin."); }
        }
        return await ProductForm(input);
    }
    private async Task<IActionResult> ProductForm(ProductEditor model)
    {
        ViewBag.Categories = await catalog.CategoriesAsync();
        ViewBag.ProductImages = model.Id == 0 ? new List<ProductImage>() : (await catalog.ProductAsync(model.Id))?.Images.ToList() ?? [];
        return View("Product", model);
    }
    [HttpGet]
    public async Task<IActionResult> Category(int id = 0)
    {
        var c = id == 0 ? null : await catalog.CategoryAsync(id);
        if (id != 0 && c is null) return NotFound();
        return View(c is null ? new CategoryEditor() : new CategoryEditor { Id = c.Id, Name = c.Name, Description = c.Description, IsActive = c.IsActive });
    }
    [HttpPost]
    public async Task<IActionResult> Category(CategoryEditor input)
    {
        if (ModelState.IsValid)
        {
            var error = await catalog.SaveCategoryAsync(input);
            if (error is null) return RedirectToAction(nameof(Categories));
            ModelState.AddModelError("", error);
        }
        return View(input);
    }
    [HttpPost]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        TempData["AdminMessage"] = await catalog.DeleteProductAsync(id) ?? "Ürün katalogdan kaldırıldı; geçmiş sipariş kayıtları korunuyor.";
        return RedirectToAction(nameof(Products));
    }
    [HttpPost]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        TempData["AdminMessage"] = await catalog.DeleteCategoryAsync(id) ?? "Kategori pasifleştirildi.";
        return RedirectToAction(nameof(Categories));
    }
    [HttpPost, RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Upload(int id, IFormFile? image)
    {
        if (await catalog.ProductAsync(id) is null) return NotFound();
        if (image is null || image.Length == 0 || image.Length > 5 * 1024 * 1024)
        { TempData["AdminMessage"] = "En fazla 5 MB boyutunda PNG, JPEG veya WebP seçin."; return RedirectToAction(nameof(Product), new { id }); }
        using var input = image.OpenReadStream();
        var header = new byte[12]; var read = await input.ReadAsync(header);
        var extension = read >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10}) ? ".png"
            : read >= 3 && header[0] == 255 && header[1] == 216 && header[2] == 255 ? ".jpg"
            : read == 12 && System.Text.Encoding.ASCII.GetString(header, 0, 4) == "RIFF" && System.Text.Encoding.ASCII.GetString(header, 8, 4) == "WEBP" ? ".webp" : null;
        if (extension is null) { TempData["AdminMessage"] = "Dosya içeriği desteklenen görsel türlerinden biri değil."; return RedirectToAction(nameof(Product), new { id }); }
        var directory = Path.Combine(environment.WebRootPath, "uploads", "products"); Directory.CreateDirectory(directory);
        var name = Guid.NewGuid().ToString("N") + extension; var path = Path.Combine(directory, name);
        await using (var output = new FileStream(path, FileMode.CreateNew))
        { await output.WriteAsync(header.AsMemory(0, read)); await input.CopyToAsync(output); }
        try { await catalog.AddImageAsync(id, "/uploads/products/" + name); }
        catch { System.IO.File.Delete(path); throw; }
        return RedirectToAction(nameof(Product), new { id });
    }
}
