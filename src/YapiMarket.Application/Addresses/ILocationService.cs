namespace YapiMarket.Application.Addresses;

public interface ILocationService
{
    IReadOnlyList<string> GetProvinces();
    IReadOnlyList<string> GetDistricts(string? province);
    bool IsValid(string province, string district);
}
