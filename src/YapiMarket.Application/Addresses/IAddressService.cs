namespace YapiMarket.Application.Addresses;

public sealed record AddressInput(string Title, string RecipientName, string PhoneNumber,
    string City, string District, string PostalCode, string AddressLine);
public sealed record AddressDetails(int Id, string Title, string RecipientName, string PhoneNumber,
    string City, string District, string PostalCode, string AddressLine);

public interface IAddressService
{
    Task<IReadOnlyList<AddressDetails>> GetAllAsync(string userId, CancellationToken cancellationToken = default);
    Task<AddressDetails?> GetAsync(string userId, int id, CancellationToken cancellationToken = default);
    Task<int> CreateAsync(string userId, AddressInput input, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(string userId, int id, AddressInput input, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string userId, int id, CancellationToken cancellationToken = default);
}
