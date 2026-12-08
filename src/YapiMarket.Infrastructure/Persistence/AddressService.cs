using Microsoft.EntityFrameworkCore;
using YapiMarket.Application.Addresses;
using YapiMarket.Domain.Entities;

namespace YapiMarket.Infrastructure.Persistence;

public sealed class AddressService(YapiMarketDbContext db) : IAddressService
{
    public async Task<IReadOnlyList<AddressDetails>> GetAllAsync(string userId, CancellationToken cancellationToken = default)
        => await db.Addresses.AsNoTracking().Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id)
            .Select(x => new AddressDetails(x.Id, x.Title, x.RecipientName, x.PhoneNumber,
                x.City, x.District, x.PostalCode, x.AddressLine)).ToListAsync(cancellationToken);

    public async Task<AddressDetails?> GetAsync(string userId, int id, CancellationToken cancellationToken = default)
        => await db.Addresses.AsNoTracking().Where(x => x.Id == id && x.UserId == userId)
            .Select(x => new AddressDetails(x.Id, x.Title, x.RecipientName, x.PhoneNumber,
                x.City, x.District, x.PostalCode, x.AddressLine)).SingleOrDefaultAsync(cancellationToken);

    public async Task<int> CreateAsync(string userId, AddressInput input, CancellationToken cancellationToken = default)
    {
        var address = new Address { UserId = userId };
        Apply(address, input);
        db.Addresses.Add(address);
        await db.SaveChangesAsync(cancellationToken);
        return address.Id;
    }

    public async Task<bool> UpdateAsync(string userId, int id, AddressInput input, CancellationToken cancellationToken = default)
    {
        var address = await db.Addresses.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);
        if (address is null) return false;
        Apply(address, input);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(string userId, int id, CancellationToken cancellationToken = default)
    {
        var address = await db.Addresses.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);
        if (address is null) return false;
        db.Addresses.Remove(address);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static void Apply(Address address, AddressInput input)
    {
        address.Title = input.Title.Trim();
        address.RecipientName = input.RecipientName.Trim();
        address.PhoneNumber = input.PhoneNumber.Trim();
        address.City = input.City.Trim();
        address.District = input.District.Trim();
        address.PostalCode = input.PostalCode.Trim();
        address.AddressLine = input.AddressLine.Trim();
    }
}
