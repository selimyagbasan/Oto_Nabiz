using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using OtoNabiz.Api;
using OtoNabiz.Data;

// OtoNabız sunucusu: SQL Server veritabanına bağlanan ASP.NET Core Web API.
// Masaüstü istemciler bu sunucuya HTTPS üzerinden bağlanır.

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseWindowsService(o => o.ServiceName = "OtoNabiz");

// Gizli ayarlar (AI anahtarı vb.) Git'e girmeyen yerel dosyada tutulur; ortam değişkenleri yine önceliklidir.
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Configuration.AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: false);
    builder.Configuration.AddEnvironmentVariables();
}

var connection = builder.Configuration.GetConnectionString("OtoNabiz")
    ?? throw new InvalidOperationException("Bağlantı dizesi yok: ConnectionStrings__OtoNabiz ortam değişkenini veya appsettings.local.json dosyasını tanımlayın.");
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connection));
AddIdentity(builder.Services);
AddDataProtection(builder.Services);
AddApplicationServices(builder.Services);
builder.Services.AddControllers();
AddRateLimits(builder.Services);

var app = builder.Build();
if (args.Contains("--initialize"))
{
    await DatabaseInitializer.Run(app.Services, builder.Configuration, args);
    return;
}

if (args.Contains("--reset-password"))
{
    await DatabaseInitializer.ResetPassword(app.Services, builder.Configuration);
    return;
}

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseAuthentication();
app.UseMiddleware<ActiveUserMiddleware>();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok", application = "OtoNabız" })).AllowAnonymous();
app.Run();

static void AddIdentity(IServiceCollection services)
{
    services.AddIdentityCore<AppUser>(o =>
        {
            o.Password.RequiredLength = 10;
            o.Password.RequireNonAlphanumeric = true;
            o.Lockout.MaxFailedAccessAttempts = 5;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
        })
        .AddErrorDescriber<TurkishIdentityErrors>()
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<AppDbContext>()
        .AddSignInManager()
        .AddDefaultTokenProviders();
    services.AddAuthentication(IdentityConstants.BearerScheme)
        .AddBearerToken(IdentityConstants.BearerScheme, o => o.BearerTokenExpiration = TimeSpan.FromHours(4));
    services.AddAuthorization();
}

static void AddDataProtection(IServiceCollection services)
{
    var keysDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OtoNabiz", "keys");
    var protection = services.AddDataProtection().SetApplicationName("OtoNabiz").PersistKeysToFileSystem(new DirectoryInfo(keysDir));
    if (OperatingSystem.IsWindows()) protection.ProtectKeysWithDpapi();
}

/// <summary>İş katmanı ve yapay zekâ asistanı. Bulut asistanı başarısız olursa çevrimdışı özet devreye girer.</summary>
static void AddApplicationServices(IServiceCollection services)
{
    services.AddScoped<Workshop>();
    services.AddHttpClient<OpenAiUyumluAsistan>(c => c.Timeout = TimeSpan.FromSeconds(50));
    services.AddScoped<KayitOzetAsistani>();
    services.AddScoped<IAracAsistani>(sp => new YedekliAsistan(
        sp.GetRequiredService<OpenAiUyumluAsistan>(),
        sp.GetRequiredService<KayitOzetAsistani>(),
        sp.GetRequiredService<ILogger<YedekliAsistan>>()));
}

static void AddRateLimits(IServiceCollection services)
{
    static FixedWindowRateLimiterOptions PerMinute(int limit) => new() { PermitLimit = limit, Window = TimeSpan.FromMinutes(1) };
    static string ClientIp(HttpContext ctx) => ctx.Connection.RemoteIpAddress?.ToString() ?? "local";

    services.AddRateLimiter(o =>
    {
        o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(
            ctx => RateLimitPartition.GetFixedWindowLimiter(ClientIp(ctx), _ => PerMinute(300)));
        o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(ClientIp(ctx), _ => PerMinute(15)));
        o.AddPolicy("chat", ctx => RateLimitPartition.GetFixedWindowLimiter(
            ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous", _ => PerMinute(8)));
    });
}

public partial class Program;
