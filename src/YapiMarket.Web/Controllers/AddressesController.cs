using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YapiMarket.Application.Addresses;
using YapiMarket.Web.Models;

namespace YapiMarket.Web.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
public class AddressesController(IAddressService addresses, ILocationService locations) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
        => View(await addresses.GetAllAsync(UserId, cancellationToken));

    [HttpGet]
    public IActionResult Create() => AddressForm(new AddressViewModel(), "Create");

    [HttpPost]
    public async Task<IActionResult> Create(AddressViewModel model, CancellationToken cancellationToken)
    {
        ValidateLocation(model);
        if (!ModelState.IsValid) return AddressForm(model, "Create");
        await addresses.CreateAsync(UserId, model.ToInput(), cancellationToken);
        TempData["AddressSuccess"] = "Adresiniz kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var address = await addresses.GetAsync(UserId, id, cancellationToken);
        if (address is null) return NotFound();
        return AddressForm(new AddressViewModel
        {
            Title = address.Title, RecipientName = address.RecipientName, PhoneNumber = address.PhoneNumber,
            City = address.City, District = address.District, PostalCode = address.PostalCode, AddressLine = address.AddressLine
        }, "Edit", id);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, AddressViewModel model, CancellationToken cancellationToken)
    {
        if (await addresses.GetAsync(UserId, id, cancellationToken) is null) return NotFound();
        ValidateLocation(model);
        if (!ModelState.IsValid) return AddressForm(model, "Edit", id);
        if (!await addresses.UpdateAsync(UserId, id, model.ToInput(), cancellationToken)) return NotFound();
        TempData["AddressSuccess"] = "Adresiniz güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var address = await addresses.GetAsync(UserId, id, cancellationToken);
        return address is null ? NotFound() : View(address);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        if (!await addresses.DeleteAsync(UserId, id, cancellationToken)) return NotFound();
        TempData["AddressSuccess"] = "Adresiniz silindi.";
        return RedirectToAction(nameof(Index));
    }

    private ViewResult AddressForm(AddressViewModel model, string action, int? id = null)
    {
        model.Provinces = locations.GetProvinces();
        model.Districts = locations.GetDistricts(model.City);
        ViewData["Title"] = action == "Create" ? "Yeni adres" : "Adresi düzenle";
        ViewData["FormAction"] = action;
        ViewData["AddressId"] = id;
        return View("Form", model);
    }

    [HttpGet]
    public IActionResult Districts(string? city) => Json(locations.GetDistricts(city));

    private void ValidateLocation(AddressViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.City) && !locations.GetProvinces().Contains(model.City))
            ModelState.AddModelError(nameof(model.City), "Listeden geçerli bir il seçin.");
        if (!string.IsNullOrWhiteSpace(model.District) && !locations.IsValid(model.City, model.District))
            ModelState.AddModelError(nameof(model.District), "Seçtiğiniz ile ait bir ilçe seçin.");
    }
}
