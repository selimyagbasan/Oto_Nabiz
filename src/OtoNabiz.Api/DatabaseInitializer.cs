using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using OtoNabiz.Data;

namespace OtoNabiz.Api;

/// <summary>
/// <c>--initialize</c> komutu: veritabanı geçişlerini uygular, rolleri ve ilk yöneticiyi oluşturur.
/// İsteğe bağlı <c>--seed-demo</c> ve <c>--demo-records</c> bayrakları ders demosu içindir.
/// </summary>
public static class DatabaseInitializer
{
    private const string DefaultAdminName = "yonetici";
    private static readonly string[] Roles = ["Admin", "Staff"];

    public static async Task Run(IServiceProvider services, IConfiguration config, string[] args)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles)
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));

        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        if (!await users.Users.AnyAsync()) await CreateFirstAdmin(users, config);
        if (args.Contains("--seed-demo")) await DemoSeed.Run(db);
        if (args.Contains("--demo-records"))
            Console.WriteLine(await DemoRecords.Run(db) ? "Örnek kayıtlar eklendi." : "Örnek kayıtlar zaten var; değişiklik yapılmadı.");
        Console.WriteLine("Veritabanı ve ilk yönetici hazır.");
    }

    /// <summary>Veritabanı, tablolar veya ilk kullanıcı yoksa true. SQL Server'a ulaşılamazsa hata fırlatır.</summary>
    public static async Task<bool> NeedsSetup(AppDbContext db)
    {
        if (!await db.GetService<IRelationalDatabaseCreator>().ExistsAsync()) return true;
        if (!(await db.Database.GetAppliedMigrationsAsync()).Any()) return true;
        return !await db.Users.AnyAsync();
    }

    private static async Task CreateFirstAdmin(UserManager<AppUser> users, IConfiguration config)
    {
        var name = config["Bootstrap:UserName"] ?? DefaultAdminName;
        var password = config["Bootstrap:Password"]
            ?? throw new InvalidOperationException("İlk kurulum için Bootstrap__Password gerekli.");
        var user = new AppUser { UserName = name };
        ThrowIfFailed(await users.CreateAsync(user, password));
        await users.AddToRoleAsync(user, "Admin");
    }

    /// <summary>
    /// <c>--reset-password</c> komutu: sunucuya erişimi olan yöneticinin unutulan parolayı yenilemesi içindir.
    /// Güvenlik damgası yenilendiği için hesabın açık oturumları da kapanır.
    /// </summary>
    public static async Task ResetPassword(IServiceProvider services, IConfiguration config)
    {
        var name = config["Bootstrap:UserName"] ?? DefaultAdminName;
        var password = config["Bootstrap:Password"]
            ?? throw new InvalidOperationException("Yeni parola için Bootstrap__Password gerekli.");
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = await users.FindByNameAsync(name)
            ?? throw new InvalidOperationException($"Kullanıcı bulunamadı: {name}");
        var token = await users.GeneratePasswordResetTokenAsync(user);
        ThrowIfFailed(await users.ResetPasswordAsync(user, token, password));
        ThrowIfFailed(await users.SetLockoutEndDateAsync(user, null));
        ThrowIfFailed(await users.ResetAccessFailedCountAsync(user));
        Console.WriteLine($"Parola yenilendi: {name}");
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(x => x.Description)));
    }
}
