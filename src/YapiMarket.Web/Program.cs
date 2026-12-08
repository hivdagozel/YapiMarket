using YapiMarket.Infrastructure;
using YapiMarket.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using YapiMarket.Infrastructure.Identity;
using YapiMarket.Web.Realtime;
using YapiMarket.Application.Orders;
using YapiMarket.Web.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options => options.ModelBinderProviders.Insert(0, new InvariantDecimalBinderProvider()));
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSignalR();
builder.Services.AddSingleton<VisitorTracker>();
builder.Services.AddScoped<IRealtimeNotifier, SignalRNotifier>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CartIdentity>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<YapiMarketDbContext>();
    await CatalogSeeder.SeedAsync(db);
    await CatalogExpansionSeeder.SeedAsync(db);
    await CatalogRangeSeeder.SeedAsync(db);
}

await using (var scope = app.Services.CreateAsyncScope())
{
    await IdentitySeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>(),
        scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(), builder.Configuration,
        app.Environment.IsDevelopment());
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

if (!app.Environment.IsDevelopment() || (builder.Configuration["urls"]?.Contains("https://", StringComparison.OrdinalIgnoreCase) ?? false))
    app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseMiddleware<GuestCartMergeMiddleware>();
app.UseAuthorization();

app.MapStaticAssets();
app.MapHub<NotificationHub>("/notificationsHub");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
