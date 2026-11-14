using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OtoNabiz.Core;
using OtoNabiz.Data;

namespace OtoNabiz.Api;

/// <summary>
/// Tüm istekler için merkezi hata yönetimi: istisnaları kullanıcıya anlamlı,
/// iç ayrıntı sızdırmayan Türkçe mesajlara çevirir. Yalnızca HTTPS kabul edilir.
/// </summary>
public sealed class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> log)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            if (!ctx.Request.IsHttps)
            {
                await Reply(ctx, StatusCodes.Status400BadRequest, "HTTPS bağlantısı gerekli.");
                return;
            }
            await next(ctx);
        }
        catch (BusinessException ex)
        {
            await Reply(ctx, ex.Status, ex.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            await Reply(ctx, StatusCodes.Status409Conflict, "Kayıt değişmiş. Yenileyip tekrar deneyin.");
        }
        catch (DbUpdateException ex)
        {
            log.LogWarning("Database write failed: {Type}", ex.GetType().Name);
            await Reply(ctx, StatusCodes.Status409Conflict, "Kayıt çakışması veya veri kuralı ihlali. Listeyi yenileyin.");
        }
        catch (SqlException)
        {
            await Reply(ctx, StatusCodes.Status503ServiceUnavailable, "Veritabanı işlemi tamamlanamadı. Bağlantıyı kontrol edip yenileyin.");
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Request failed: {TraceId}", ctx.TraceIdentifier);
            await Reply(ctx, StatusCodes.Status500InternalServerError, "İşlem tamamlanamadı. Sunucu kayıtlarını kontrol edin.");
        }
    }

    private static Task Reply(HttpContext ctx, int status, string detail)
    {
        ctx.Response.StatusCode = status;
        return ctx.Response.WriteAsJsonAsync(new { detail });
    }
}

/// <summary>Pasife alınan veya güvenlik damgası değişen kullanıcının eski oturumunu reddeder.</summary>
public sealed class ActiveUserMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext ctx, UserManager<AppUser> users)
    {
        if (ctx.User.Identity?.IsAuthenticated == true)
        {
            var user = await users.GetUserAsync(ctx.User);
            var stamp = ctx.User.FindFirstValue("AspNet.Identity.SecurityStamp");
            if (user == null || !user.Active || stamp != await users.GetSecurityStampAsync(user))
            {
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }
        }
        await next(ctx);
    }
}
