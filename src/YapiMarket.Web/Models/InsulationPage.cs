using YapiMarket.Application.Insulation;

namespace YapiMarket.Web.Models;

public sealed record InsulationPage(InsulationRequest Input, IReadOnlyList<InsulationProduct> Products, InsulationEstimate? Estimate);
