using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using OtoNabiz.Contracts;
using OtoNabiz.Core;
using OtoNabiz.Data;

namespace OtoNabiz.Api;

/// <summary>Personel girişi. Başarılı girişte 4 saat geçerli taşıyıcı (bearer) belirteç döner.</summary>
[ApiController, Route("api/auth")]
public class AuthController(UserManager<AppUser> users, SignInManager<AppUser> signIn) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginRequest input)
    {
        var user = await users.FindByNameAsync(input.UserName);
        if (user == null || !user.Active)
            return Unauthorized(new { detail = "Kullanıcı adı veya parola hatalı." });

        var result = await signIn.CheckPasswordSignInAsync(user, input.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
            return Unauthorized(new { detail = "Giriş yapılamadı. Bilgileri kontrol edin veya kilit süresinin dolmasını bekleyin." });

        var principal = await signIn.CreateUserPrincipalAsync(user);
        return SignIn(principal, new AuthenticationProperties(), IdentityConstants.BearerScheme);
    }

    [HttpGet("me"), Authorize]
    public MeResponse Me() => new(User.Identity!.Name!, User.IsInRole("Admin") ? "Admin" : "Staff");
}

/// <summary>Personel hesapları yönetimi; yalnızca yönetici rolü erişebilir.</summary>
[ApiController, Authorize(Roles = "Admin"), Route("api/users")]
public class UsersController(UserManager<AppUser> users, AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<List<UserDto>> List()
    {
        var result = new List<UserDto>();
        foreach (var u in await users.Users.OrderBy(x => x.UserName).ToListAsync())
        {
            var role = (await users.GetRolesAsync(u)).FirstOrDefault() ?? "Staff";
            result.Add(new UserDto(u.Id, u.UserName!, role, u.Active));
        }
        return result;
    }

    [HttpPost]
    public async Task<UserDto> Create(UserInput p)
    {
        if (p.Role is not ("Admin" or "Staff")) throw new BusinessException("Rol geçersiz.");
        await using var tx = await db.Database.BeginTransactionAsync();

        var user = new AppUser { UserName = p.UserName.Trim() };
        var result = await users.CreateAsync(user, p.Password);
        if (!result.Succeeded) throw new BusinessException(string.Join(" ", result.Errors.Select(x => x.Description)));

        result = await users.AddToRoleAsync(user, p.Role);
        if (!result.Succeeded) throw new BusinessException("Rol atanamadı.");

        await tx.CommitAsync();
        return new UserDto(user.Id, user.UserName, p.Role, true);
    }

    /// <summary>Hesabı aktif/pasif yapar; güvenlik damgası yenilendiği için açık oturumlar da kapanır.</summary>
    [HttpPut("{id}/state")]
    public async Task<IActionResult> State(string id, UserStateInput p)
    {
        if (id == User.FindFirstValue(ClaimTypes.NameIdentifier))
            throw new BusinessException("Kendi hesabınızı bu ekrandan pasife alamazsınız.");

        var user = await users.FindByIdAsync(id) ?? throw new BusinessException("Kullanıcı bulunamadı.", 404);
        user.Active = p.Active;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded) throw new BusinessException("Kullanıcı değişti; listeyi yenileyin.", 409);

        await users.UpdateSecurityStampAsync(user);
        return NoContent();
    }
}
