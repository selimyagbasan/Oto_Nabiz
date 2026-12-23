using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using OtoNabiz.Api;
using OtoNabiz.Contracts;
using Xunit;

namespace OtoNabiz.Tests;

/// <summary>Unutulan parolayı yenileyen <c>--reset-password</c> komutunun testleri.</summary>
public class PasswordResetTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Reset_replaces_password_and_clears_lockout()
    {
        const int attemptsUntilLockout = 5;
        for (var i = 0; i < attemptsUntilLockout; i++) await Login("yanlis");
        Assert.Equal(HttpStatusCode.Unauthorized, await Login(app.Password));

        var newPassword = "Yeni!" + Guid.NewGuid().ToString("N");
        await DatabaseInitializer.ResetPassword(app.Factory.Services, Config("staff", newPassword));

        Assert.Equal(HttpStatusCode.OK, await Login(newPassword));
        Assert.Equal(HttpStatusCode.Unauthorized, await Login(app.Password));
    }

    [Theory]
    [InlineData("staff", "kisa")]
    [InlineData("olmayan-kullanici", "Gecerli!Parola123")]
    public async Task Invalid_reset_is_rejected(string user, string password) =>
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => DatabaseInitializer.ResetPassword(app.Factory.Services, Config(user, password)));

    private async Task<HttpStatusCode> Login(string password)
    {
        using var client = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        return (await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("staff", password))).StatusCode;
    }

    private static IConfiguration Config(string user, string password) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["Bootstrap:UserName"] = user, ["Bootstrap:Password"] = password })
        .Build();
}
