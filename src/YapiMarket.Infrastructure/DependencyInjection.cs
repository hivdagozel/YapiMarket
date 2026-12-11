using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using YapiMarket.Infrastructure.Persistence;
using YapiMarket.Application.Catalog;
using Microsoft.AspNetCore.Identity;
using YapiMarket.Application.Accounts;
using YapiMarket.Infrastructure.Identity;
using YapiMarket.Application.Addresses;
using YapiMarket.Infrastructure.Locations;
using StackExchange.Redis;
using YapiMarket.Application.Cart;
using YapiMarket.Infrastructure.Cart;
using MassTransit;
using YapiMarket.Infrastructure.Orders;
using YapiMarket.Application.Orders;

namespace YapiMarket.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("SQL Server bağlantısı tanımlı değil. Geliştirme bağlantısını User Secrets ile ekleyin.");
        services.AddDbContext<YapiMarketDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<YapiMarket.Application.Insulation.IInsulationCatalog, InsulationCatalog>();
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        }).AddEntityFrameworkStores<YapiMarketDbContext>().AddDefaultTokenProviders();
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "YapiMarket.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromDays(7);
            options.SlidingExpiration = true;
        });
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAddressService, AddressService>();
        services.AddSingleton<ILocationService, TurkeyLocationService>();
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var options = ConfigurationOptions.Parse(configuration.GetConnectionString("Redis")
                ?? throw new InvalidOperationException("Redis bağlantısı tanımlı değil."));
            options.AbortOnConnectFail = false;
            options.ConnectTimeout = 1500;
            options.AsyncTimeout = 1500;
            options.BacklogPolicy = BacklogPolicy.FailFast;
            return ConnectionMultiplexer.Connect(options);
        });
        services.AddScoped<ICartService, RedisCartService>();
        services.AddScoped<CatalogCache>();
        services.AddScoped<IAdminCatalog, AdminCatalog>();
        services.AddScoped<ICommunityService, CommunityService>();
        services.AddScoped<ICouponLookup, CouponLookup>();
        services.AddScoped<CouponPricingService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddMassTransit(bus =>
        {
            bus.SetKebabCaseEndpointNameFormatter();
            bus.AddSagaStateMachine<OrderStateMachine, OrderState>().EntityFrameworkRepository(repo =>
            {
                repo.ConcurrencyMode = ConcurrencyMode.Optimistic;
                repo.ExistingDbContext<YapiMarketDbContext>();
                repo.UseSqlServer();
            });
            bus.AddConsumer<ReserveStockConsumer>();
            bus.AddConsumer<ProcessPaymentConsumer>();
            bus.AddConsumer<ReleaseStockConsumer>();
            bus.AddConsumer<CompleteOrderConsumer>();
            bus.AddConsumer<OrderNotificationConsumer>();
            bus.AddConsumer<StockNotificationConsumer>();
            bus.AddEntityFrameworkOutbox<YapiMarketDbContext>(outbox =>
            {
                outbox.UseSqlServer(); outbox.UseBusOutbox(); outbox.QueryDelay = TimeSpan.FromSeconds(1);
            });
            bus.AddConfigureEndpointsCallback((context, name, endpoint) =>
            {
                endpoint.UseMessageRetry(r => r.Intervals(500, 1000, 2000, 5000));
                endpoint.UseEntityFrameworkOutbox<YapiMarketDbContext>(context);
            });
            bus.UsingRabbitMq((context, rabbit) =>
            {
                rabbit.Host(configuration["Rabbit:Host"] ?? "localhost", (ushort)(configuration.GetValue<int?>("Rabbit:Port") ?? 5673), configuration["Rabbit:VirtualHost"] ?? "/", host =>
                {
                    host.Username(configuration["Rabbit:User"] ?? "yapimarket");
                    host.Password(configuration["Rabbit:Password"] ?? throw new InvalidOperationException("Rabbit:Password ayarı gereklidir."));
                });
                rabbit.ConfigureEndpoints(context);
            });
        });
        services.AddHostedService<OrderRecoveryWorker>();
        return services;
    }
}
