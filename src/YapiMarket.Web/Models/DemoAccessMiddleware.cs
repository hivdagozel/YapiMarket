using System.Security.Cryptography;
using System.Text;

namespace YapiMarket.Web.Models;

public sealed class DemoAccessMiddleware(RequestDelegate next, IConfiguration configuration)
{
    private readonly byte[] expected = SHA256.HashData(Encoding.UTF8.GetBytes("demo:" + configuration["Demo:AccessPassword"]));

    public async Task InvokeAsync(HttpContext context)
    {
        var header = context.Request.Headers.Authorization.ToString();
        var valid = false;
        if (header.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var supplied = Convert.FromBase64String(header[6..].Trim());
                valid = CryptographicOperations.FixedTimeEquals(SHA256.HashData(supplied), expected);
            }
            catch (FormatException) { }
        }
        context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow, noarchive";
        if (valid) { await next(context); return; }
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.Headers.WWWAuthenticate = "Basic realm=\"YapiMarket Company Preview\", charset=\"UTF-8\"";
        context.Response.Headers.CacheControl = "no-store";
        await context.Response.WriteAsync("YapiMarket sirket onizlemesi. Erisim bilgileri gereklidir.");
    }
}
