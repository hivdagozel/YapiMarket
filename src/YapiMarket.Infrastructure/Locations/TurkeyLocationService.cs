using System.Globalization;
using System.Text.Json;
using YapiMarket.Application.Addresses;

namespace YapiMarket.Infrastructure.Locations;

public sealed class TurkeyLocationService : ILocationService
{
    private static readonly StringComparer Comparer = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), true);
    private readonly Dictionary<string, IReadOnlyList<string>> locations;

    public TurkeyLocationService()
    {
        using var stream = typeof(TurkeyLocationService).Assembly.GetManifestResourceStream(
            "YapiMarket.Infrastructure.Locations.turkey-locations.json")
            ?? throw new InvalidOperationException("İl/ilçe verisi bulunamadı.");
        var provinces = JsonSerializer.Deserialize<List<Province>>(stream)
            ?? throw new InvalidOperationException("İl/ilçe verisi okunamadı.");
        locations = provinces.ToDictionary(x => x.Name,
            x => (IReadOnlyList<string>)Array.AsReadOnly(x.Districts.OrderBy(n => n, Comparer).ToArray()), Comparer);
    }

    public IReadOnlyList<string> GetProvinces() => locations.Keys.OrderBy(x => x, Comparer).ToArray();
    public IReadOnlyList<string> GetDistricts(string? province) =>
        province is not null && locations.TryGetValue(province, out var districts) ? districts : [];
    public bool IsValid(string province, string district) => GetDistricts(province).Contains(district, Comparer);
    private sealed record Province(string Name, string[] Districts);
}
