using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OtoNabiz.Api;
using OtoNabiz.Contracts;
using OtoNabiz.Core;
using OtoNabiz.Data;
using Xunit;

namespace OtoNabiz.Tests;

/// <summary>
/// Gerçek API'yi geçici bir SQL Server veritabanıyla ayağa kaldırır.
/// Her test sınıfı kendi <c>OtoNabizTest_*</c> veritabanını kullanır ve sonunda yalnız onu siler.
/// </summary>
public sealed class AppFixture : IAsyncLifetime
{
    private const string DatabasePrefix = "OtoNabizTest_";

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public HttpClient Admin { get; private set; } = null!;
    public HttpClient Staff { get; private set; } = null!;
    public RecordingAssistant Ai { get; } = new();
    public string Password { get; } = "Test!" + Guid.NewGuid().ToString("N");
    public string Database { get; } = DatabasePrefix + Guid.NewGuid().ToString("N");

    public async Task InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable("OTONABIZ_TEST_SERVER") ?? "(localdb)\\MSSQLLocalDB";
        var connection = new SqlConnectionStringBuilder
        {
            DataSource = server, InitialCatalog = Database, IntegratedSecurity = true, TrustServerCertificate = true
        };
        Environment.SetEnvironmentVariable("ConnectionStrings__OtoNabiz", connection.ConnectionString);

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseContentRoot(Path.Combine(FindSolutionRoot(), "src", "OtoNabiz.Api"))
            .UseEnvironment("Testing")
            .ConfigureServices(s =>
            {
                s.RemoveAll<IAracAsistani>();
                s.AddSingleton<IAracAsistani>(Ai);
            }));

        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        foreach (var role in new[] { "Admin", "Staff" })
        {
            await roles.CreateAsync(new IdentityRole(role));
            var user = new AppUser { UserName = role.ToLowerInvariant() };
            Assert.True((await users.CreateAsync(user, Password)).Succeeded);
            await users.AddToRoleAsync(user, role);
        }
        Admin = await Client("admin");
        Staff = await Client("staff");
    }

    private static string FindSolutionRoot()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "OtoNabiz.sln"))) root = root.Parent;
        return root?.FullName ?? throw new DirectoryNotFoundException("OtoNabiz.sln bulunamadı.");
    }

    private async Task<HttpClient> Client(string name)
    {
        var client = Factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(name, Password));
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        return client;
    }

    public async Task<T> Db<T>(Func<AppDbContext, Task<T>> action)
    {
        using var scope = Factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public async Task DisposeAsync()
    {
        Admin?.Dispose();
        Staff?.Dispose();
        if (Factory == null) return;
        await Db(async db =>
        {
            var name = db.Database.GetDbConnection().Database;
            if (name != Database || !Database.StartsWith(DatabasePrefix)) throw new InvalidOperationException("Unexpected test database");
            return await db.Database.EnsureDeletedAsync();
        });
        await Factory.DisposeAsync();
    }

    /// <summary>Bir müşteri, araç, parça ve tek parça satırlı açık servis oluşturur.</summary>
    public Task<(int Order, int Part, Guid Version)> Scenario(decimal stock = 1, decimal quantity = 1) => Db(async db =>
    {
        var customer = new Customer { Name = "Private Customer", Phone = "05551234567" };
        var car = new Vehicle
        {
            Customer = customer,
            Plate = "06" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            Brand = "Demo",
            Model = "Test",
            Year = 2020,
            Mileage = 50000
        };
        var part = new Part { Code = Guid.NewGuid().ToString("N"), Name = "Test parçası", SalePrice = 100, Unit = Part.Piece };
        if (stock != 0) part.ChangeStock(stock);
        var order = new WorkOrder
        {
            Vehicle = car,
            Mileage = 50000,
            Complaint = "Bakım",
            Lines = [new ParcaKalemi { Part = part, Description = "Parça", Quantity = quantity, UnitPrice = 100 }]
        };
        db.Add(order);
        await db.SaveChangesAsync();
        return (order.Id, part.Id, order.Version);
    });
}

/// <summary>Test sahtesi: asistana giden bağlamı kaydeder, sabit yanıt döner.</summary>
public sealed class RecordingAssistant : IAracAsistani
{
    public string Context { get; private set; } = "";
    public string Ad => "Test";

    public Task<AsistanYaniti> Answer(string context, List<ChatMessage> history, string question, CancellationToken ct)
    {
        Context = context;
        return Task.FromResult(new AsistanYaniti("Kayıtlarda bulunmuyor.", Ad));
    }
}
