using System.Text;
using Microsoft.Data.SqlClient;
using OtoNabiz.Data;

namespace OtoNabiz.Api;

/// <summary>Başlatıcının okuduğu çıkış kodları (OtoNabiz.Launcher/FirstRun.cs ile aynı değerler).</summary>
public static class SetupExitCodes
{
    public const int Ready = 0;
    public const int Failed = 1;
    public const int SetupRequired = 10;
}

/// <summary>Sunucuyu açmadan çalışan kurulum komutları: --needs-setup, --initialize, --reset-password.</summary>
public static class SetupCommands
{
    /// <returns>Komut çalıştıysa çıkış kodu; argümanlarda komut yoksa null.</returns>
    public static async Task<int?> TryRun(IServiceProvider services, IConfiguration config, string[] args)
    {
        Func<Task<int>>? command =
            args.Contains("--needs-setup") ? () => NeedsSetup(services)
            : args.Contains("--initialize") ? () => Done(DatabaseInitializer.Run(services, config, args))
            : args.Contains("--reset-password") ? () => Done(DatabaseInitializer.ResetPassword(services, config))
            : null;
        if (command == null) return null;

        // Başlatıcı çıktıyı UTF-8 okur; aksi halde Türkçe karakterler bozulur.
        if (Console.IsOutputRedirected) Console.OutputEncoding = new UTF8Encoding(false);
        try
        {
            return await command();
        }
        catch (Exception ex) when (ex is InvalidOperationException or SqlException)
        {
            Console.Error.WriteLine(ex.Message);
            return SetupExitCodes.Failed;
        }
    }

    private static async Task<int> NeedsSetup(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await DatabaseInitializer.NeedsSetup(db) ? SetupExitCodes.SetupRequired : SetupExitCodes.Ready;
    }

    private static async Task<int> Done(Task work)
    {
        await work;
        return SetupExitCodes.Ready;
    }
}
