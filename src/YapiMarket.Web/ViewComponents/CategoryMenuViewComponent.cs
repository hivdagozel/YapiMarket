using Microsoft.AspNetCore.Mvc;
using YapiMarket.Application.Catalog;

namespace YapiMarket.Web.ViewComponents;

public class CategoryMenuViewComponent(ICatalogService catalog) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
        => View(await catalog.GetCategoriesAsync(HttpContext.RequestAborted));
}
