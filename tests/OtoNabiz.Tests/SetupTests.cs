using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OtoNabiz.Api;
using OtoNabiz.Data;
using Xunit;

namespace OtoNabiz.Tests;

/// <summary>Başlatıcının ilk açılışta kullandığı veritabanı denetiminin testleri.</summary>
public class SetupTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Existing_database_with_users_is_ready() =>
        Assert.False(await app.Db(DatabaseInitializer.NeedsSetup));

    [Fact]
    public async Task Missing_database_needs_setup()
    {
        var connection = await app.Db(db => Task.FromResult(db.Database.GetConnectionString()!));
        var missing = new SqlConnectionStringBuilder(connection) { InitialCatalog = "OtoNabizTest_" + Guid.NewGuid().ToString("N") };
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(missing.ConnectionString).Options);

        Assert.True(await DatabaseInitializer.NeedsSetup(db));
    }
}
