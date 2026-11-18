using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace OtoNabiz.Tests;

/// <summary>Yedek alınan veritabanının ayrı bir veritabanına eksiksiz geri yüklendiğini doğrular.</summary>
public class BackupTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Backup_restores_into_a_separate_database()
    {
        await app.Scenario(7);
        var source = app.Database;
        var clone = source + "_Restore";
        Assert.StartsWith("OtoNabizTest_", source);
        Assert.Matches("^[A-Za-z0-9_]+$", source);

        var folder = Path.Combine(AppContext.BaseDirectory, "TestBackups");
        Directory.CreateDirectory(folder);
        var backup = Path.Combine(folder, source + ".bak");
        var data = Path.Combine(folder, clone + ".mdf");
        var log = Path.Combine(folder, clone + ".ldf");

        var connectionString = await app.Db(db => Task.FromResult(db.Database.GetConnectionString()!));
        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        var logical = await LogicalFileNames(connection);

        async Task Exec(string sql)
        {
            using var command = new SqlCommand(sql, connection) { CommandTimeout = 60 };
            command.Parameters.AddWithValue("@backup", backup);
            command.Parameters.AddWithValue("@data", data);
            command.Parameters.AddWithValue("@log", log);
            await command.ExecuteNonQueryAsync();
        }

        try
        {
            await Exec($"BACKUP DATABASE [{source}] TO DISK=@backup WITH COPY_ONLY,CHECKSUM,INIT");
            await Exec("RESTORE VERIFYONLY FROM DISK=@backup WITH CHECKSUM");
            await connection.ChangeDatabaseAsync("master");
            await Exec($"RESTORE DATABASE [{clone}] FROM DISK=@backup WITH " +
                       $"MOVE N'{Escape(logical[0])}' TO @data, MOVE N'{Escape(logical[1])}' TO @log, RECOVERY");

            using var check = new SqlCommand(
                $"SELECT (SELECT COUNT(*) FROM [{source}].dbo.Orders)-(SELECT COUNT(*) FROM [{clone}].dbo.Orders), " +
                $"(SELECT SUM(Stock) FROM [{source}].dbo.Parts)-(SELECT SUM(Stock) FROM [{clone}].dbo.Parts)", connection);
            using var reader = await check.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal(0, reader.GetInt32(0));
            Assert.Equal(0, reader.GetDecimal(1));
        }
        finally
        {
            await connection.ChangeDatabaseAsync("master");
            await Exec($"IF DB_ID(N'{clone}') IS NOT NULL BEGIN ALTER DATABASE [{clone}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{clone}]; END");
            if (File.Exists(backup)) File.Delete(backup);
        }
    }

    private static string Escape(string value) => value.Replace("'", "''");

    private static async Task<List<string>> LogicalFileNames(SqlConnection connection)
    {
        var names = new List<string>();
        using var command = new SqlCommand("SELECT name FROM sys.database_files ORDER BY type", connection);
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) names.Add(reader.GetString(0));
        return names;
    }
}
