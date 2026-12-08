using System.Globalization;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using YapiMarket.Application.Cart;
using YapiMarket.Domain.Entities;
using YapiMarket.Domain.Enums;
using YapiMarket.Infrastructure.Persistence;

namespace YapiMarket.Infrastructure.Cart;

public sealed class RedisCartService(IConnectionMultiplexer redis, YapiMarketDbContext db) : ICartService
{
    private const int LifetimeSeconds = 7 * 24 * 60 * 60;
    private const string ReadScript = """
        local values = redis.call('HGETALL', KEYS[1])
        if #values > 0 then redis.call('EXPIRE', KEYS[1], ARGV[1]) end
        return values
        """;
    private const string WriteScript = """
        local quantity = tonumber(ARGV[2])
        if ARGV[3] == 'update' and redis.call('HEXISTS', KEYS[1], ARGV[1]) == 0 then return -1 end
        if ARGV[3] == 'add' then
            quantity = quantity + tonumber(redis.call('HGET', KEYS[1], ARGV[1]) or '0')
        end
        if quantity > tonumber(ARGV[4]) then return 0 end
        redis.call('HSET', KEYS[1], ARGV[1], quantity)
        redis.call('EXPIRE', KEYS[1], ARGV[5])
        return 1
        """;
    private const string RemoveScript = """
        redis.call('HDEL', KEYS[1], ARGV[1])
        if redis.call('HLEN', KEYS[1]) == 0 then
            redis.call('DEL', KEYS[1])
        else
            redis.call('EXPIRE', KEYS[1], ARGV[2])
        end
        return 1
        """;

    private static RedisKey Key(string userId) => $"cart:{userId}";

    public async Task<CartSnapshot> GetAsync(string userId)
    {
        try
        {
            var values = (RedisResult[])(await redis.GetDatabase().ScriptEvaluateAsync(ReadScript,
                [Key(userId)], [LifetimeSeconds]))!;
            var quantities = new Dictionary<int, decimal>();
            for (var i = 0; i < values.Length; i += 2)
                quantities.Add((int)values[i], (long)values[i + 1] / 1000m);
            var ids = quantities.Keys.ToArray();
            var products = await db.Products.AsNoTracking().Include(x => x.Category)
                .Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
            var items = quantities.Select(pair => products.TryGetValue(pair.Key, out var p)
                ? new CartItem(p.Id, p.Name, Unit(p.Unit), pair.Value, p.Price, p.StockQuantity,
                    p.IsActive && p.Category.IsActive && p.StockQuantity > 0, IsWhole(p.Unit), p.ColorName, p.ColorCode)
                : new CartItem(pair.Key, "Artık satışta olmayan ürün", "adet", pair.Value, 0, 0, false, true))
                .OrderBy(x => x.Name).ToList();
            return new(items);
        }
        catch (RedisException ex) { throw new CartUnavailableException(ex); }
    }

    public async Task<int> CountAsync(string userId)
    {
        try { return (int)await redis.GetDatabase().HashLengthAsync(Key(userId)); }
        catch (RedisException ex) { throw new CartUnavailableException(ex); }
    }

    public Task<CartResult> AddAsync(string userId, int productId, decimal quantity)
        => WriteAsync(userId, productId, quantity, "add");
    public Task<CartResult> UpdateAsync(string userId, int productId, decimal quantity)
        => WriteAsync(userId, productId, quantity, "update");

    private async Task<CartResult> WriteAsync(string userId, int productId, decimal quantity, string operation)
    {
        if (quantity <= 0 || quantity > 1000000 || decimal.Round(quantity, 3) != quantity)
            return new(false, "Miktar 0'dan büyük, en fazla 1.000.000 ve en çok üç ondalık basamaklı olmalıdır.");
        var product = await db.Products.AsNoTracking().Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == productId);
        if (product is null || !product.IsActive || !product.Category.IsActive || product.StockQuantity <= 0)
            return new(false, "Ürün satışta değil veya stokta bulunmuyor.");
        if (IsWhole(product.Unit) && quantity != decimal.Truncate(quantity))
            return new(false, "Adet, torba ve kutu ile satılan ürünlerde tam sayı girin.");
        var maximum = Math.Min(product.StockQuantity, 1000000m);
        try
        {
            var result = (int)await redis.GetDatabase().ScriptEvaluateAsync(WriteScript, [Key(userId)],
                [productId, (long)(quantity * 1000), operation, (long)decimal.Floor(maximum * 1000), LifetimeSeconds]);
            return result == 1
                ? new(true, operation == "add" ? "Ürün sepetinize eklendi." : "Sepet miktarı güncellendi.")
                : result == -1 ? new(false, "Ürün artık sepetinizde bulunmuyor.")
                : new(false, $"Sepetteki toplam miktar stok sınırını aşamaz. Mevcut stok: {product.StockQuantity.ToString("0.###", CultureInfo.GetCultureInfo("tr-TR"))} {Unit(product.Unit)}.");
        }
        catch (RedisException ex) { throw new CartUnavailableException(ex); }
    }

    public async Task RemoveAsync(string userId, int productId)
    {
        try { await redis.GetDatabase().ScriptEvaluateAsync(RemoveScript, [Key(userId)], [productId, LifetimeSeconds]); }
        catch (RedisException ex) { throw new CartUnavailableException(ex); }
    }

    private static bool IsWhole(ProductUnit unit) => unit is ProductUnit.Piece or ProductUnit.Bag or ProductUnit.Box;
    public async Task<bool> MergeAsync(string sourceId, string userId)
    {
        try
        {
            var source = await redis.GetDatabase().HashGetAllAsync(Key(sourceId));
            if (source.Length == 0) return true;
            var ids = source.Select(x => int.Parse(x.Name.ToString(), CultureInfo.InvariantCulture)).ToArray();
            var products = await db.Products.Include(x => x.Category).AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
            var args = new List<RedisValue> { LifetimeSeconds };
            foreach (var id in ids)
            {
                var maximum = products.TryGetValue(id, out var p) && p.IsActive && p.Category.IsActive ? Math.Min(1000000, p.StockQuantity) : 0;
                if (p is not null && IsWhole(p.Unit)) maximum = decimal.Floor(maximum);
                args.Add(id); args.Add((long)(maximum * 1000));
            }
            var remaining = (long)await redis.GetDatabase().ScriptEvaluateAsync("""
                for i = 2, #ARGV, 2 do
                    local amount = tonumber(redis.call('HGET', KEYS[1], ARGV[i]) or '0')
                    local existing = tonumber(redis.call('HGET', KEYS[2], ARGV[i]) or '0')
                    local total = math.min(amount + existing, tonumber(ARGV[i+1]))
                    if total > 0 then redis.call('HSET', KEYS[2], ARGV[i], total) end
                    redis.call('HDEL', KEYS[1], ARGV[i])
                end
                if redis.call('HLEN', KEYS[2]) > 0 then redis.call('EXPIRE', KEYS[2], ARGV[1]) end
                return redis.call('HLEN', KEYS[1])
                """, [Key(sourceId), Key(userId)], args.ToArray());
            return remaining == 0;
        }
        catch (RedisException ex) { throw new CartUnavailableException(ex); }
    }
    private static string Unit(ProductUnit unit) => unit switch
    {
        ProductUnit.Bag => "torba", ProductUnit.Meter => "metre", ProductUnit.SquareMeter => "m²",
        ProductUnit.Liter => "litre", ProductUnit.Kilogram => "kg", ProductUnit.Box => "kutu", _ => "adet"
    };
}
