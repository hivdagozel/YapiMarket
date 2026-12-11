using YapiMarket.Infrastructure;
using YapiMarket.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using YapiMarket.Infrastructure.Identity;
using YapiMarket.Web.Realtime;
using YapiMarket.Application.Orders;
using YapiMarket.Web.Models;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var companyDemo = !string.IsNullOrWhiteSpace(builder.Configuration["Demo:AccessPassword"]);

// Add services to the container.
builder.Services.AddControllersWithViews(options => options.ModelBinderProviders.Insert(0, new InvariantDecimalBinderProvider()));
builder.Services.AddInfrastructure(builder.Configuration);
if (companyDemo) builder.Services.ConfigureApplicationCookie(options => options.Cookie.Name = "YapiMarket.CompanyDemo.Auth");
builder.Services.AddSignalR();
builder.Services.AddSingleton<VisitorTracker>();
builder.Services.AddScoped<IRealtimeNotifier, SignalRNotifier>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CartIdentity>();

var app = builder.Build();

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});
if (companyDemo && builder.Configuration.GetValue("Demo:RequireAccessPassword", true))
    app.UseMiddleware<DemoAccessMiddleware>();

if (companyDemo && builder.Configuration.GetValue<bool>("Demo:InitializeDatabase"))
{
    await using var demoScope = app.Services.CreateAsyncScope();
    var demoDb = demoScope.ServiceProvider.GetRequiredService<YapiMarketDbContext>();
    if (demoDb.Database.GetDbConnection().Database != "YapiMarketCompanyDemo")
        throw new InvalidOperationException("Demo başlangıcı yalnızca ayrı şirket demo veritabanında çalıştırılabilir.");
    await demoDb.Database.MigrateAsync();
    await CatalogSeeder.SeedAsync(demoDb);
    await CatalogExpansionSeeder.SeedAsync(demoDb);
    await CatalogRangeSeeder.SeedAsync(demoDb);
}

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
    if (companyDemo && builder.Configuration.GetValue<bool>("Demo:InitializeDatabase"))
    {
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        const string email = "reviewer@example.test";
        if (await users.FindByEmailAsync(email) is null)
        {
            var reviewer = new ApplicationUser { UserName = email, Email = email, FullName = "Şirket İnceleme Yöneticisi" };
            var created = await users.CreateAsync(reviewer, builder.Configuration["Demo:AdminPassword"] ?? throw new InvalidOperationException("Demo yönetici parolası gerekli."));
            if (!created.Succeeded) throw new InvalidOperationException("Demo yöneticisi oluşturulamadı.");
            var assigned = await users.AddToRoleAsync(reviewer, "Admin");
            if (!assigned.Succeeded) throw new InvalidOperationException("Demo yönetici rolü atanamadı.");
        }
    }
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
