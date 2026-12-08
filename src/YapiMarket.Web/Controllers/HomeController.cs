using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using YapiMarket.Web.Models;
using YapiMarket.Application.Catalog;

namespace YapiMarket.Web.Controllers;

public class HomeController(ICatalogService catalog) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await catalog.GetHomeAsync(cancellationToken));
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
