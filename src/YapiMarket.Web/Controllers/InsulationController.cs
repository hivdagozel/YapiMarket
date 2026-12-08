using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using YapiMarket.Application.Insulation;
using YapiMarket.Web.Models;

namespace YapiMarket.Web.Controllers;

public class InsulationController(IInsulationCatalog catalog) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([Bind(Prefix = "Input")] InsulationRequest input, CancellationToken cancellationToken)
    {
        var products = await catalog.GetProductsAsync(cancellationToken);
        InsulationEstimate? estimate = null;
        if (ModelState.IsValid)
        {
            try { estimate = InsulationEstimator.Calculate(input, products); }
            catch (ValidationException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
            catch (InvalidOperationException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        }
        if (!ModelState.IsValid) Response.StatusCode = StatusCodes.Status400BadRequest;
        return View(new InsulationPage(input, products, estimate));
    }
}
