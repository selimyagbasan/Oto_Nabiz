using Microsoft.AspNetCore.Identity;

namespace OtoNabiz.Api;

/// <summary>Identity hata mesajlarının Türkçeleştirilmesi (temel sınıf metotlarının ezilmesi / override).</summary>
public class TurkishIdentityErrors : IdentityErrorDescriber
{
    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };

    public override IdentityError DuplicateUserName(string userName) =>
        Error(nameof(DuplicateUserName), "Bu kullanıcı adı zaten kullanılıyor.");

    public override IdentityError InvalidUserName(string? userName) =>
        Error(nameof(InvalidUserName), "Kullanıcı adında Latin harfleri, rakamlar ve .-_@+ kullanın.");

    public override IdentityError PasswordTooShort(int length) =>
        Error(nameof(PasswordTooShort), $"Parola en az {length} karakter olmalı.");

    public override IdentityError PasswordRequiresDigit() =>
        Error(nameof(PasswordRequiresDigit), "Parolada rakam gerekli.");

    public override IdentityError PasswordRequiresLower() =>
        Error(nameof(PasswordRequiresLower), "Parolada küçük harf gerekli.");

    public override IdentityError PasswordRequiresUpper() =>
        Error(nameof(PasswordRequiresUpper), "Parolada büyük harf gerekli.");

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Error(nameof(PasswordRequiresNonAlphanumeric), "Parolada özel karakter gerekli.");
}
