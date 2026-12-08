using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace YapiMarket.Infrastructure.Persistence;

public class CatalogCache(IConnectionMultiplexer redis, YapiMarketDbContext db)
{
    public async Task<T> GetAsync<T>(string block, Func<Task<T>> load)
    {
        var version = await db.CatalogRevisions.AsNoTracking().Where(x => x.Id == 1).Select(x => x.Version).SingleAsync();
        var key = $"catalog:{block}:{version}";
        try
        {
            var value = await redis.GetDatabase().StringGetAsync(key);
            if (value.HasValue) return JsonSerializer.Deserialize<T>(value.ToString())!;
        }
        catch (RedisException) { }
        var data = await load();
        try { await redis.GetDatabase().StringSetAsync(key, JsonSerializer.Serialize(data), TimeSpan.FromMinutes(15)); }
        catch (RedisException) { }
        return data;
    }

    public async Task InvalidateAsync()
    {
        var version = await db.CatalogRevisions.Where(x => x.Id == 1).Select(x => x.Version).SingleAsync();
        await db.CatalogRevisions.Where(x => x.Id == 1).ExecuteUpdateAsync(s => s.SetProperty(x => x.Version, x => x.Version + 1));
        try { await redis.GetDatabase().KeyDeleteAsync([(RedisKey)$"catalog:categories:{version}", (RedisKey)$"catalog:home:{version}", (RedisKey)$"catalog:home:featured-v2:{version}"]); }
        catch (RedisException) { }
    }
}
