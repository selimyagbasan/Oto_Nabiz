namespace OtoNabiz.Core;

/// <summary>
/// İş kuralı ihlallerini temsil eder. <see cref="Status"/> değeri API katmanında
/// HTTP durum koduna çevrilir (400 doğrulama, 404 bulunamadı, 409 çakışma vb.).
/// </summary>
public sealed class BusinessException(string message, int status = 400) : Exception(message)
{
    public int Status { get; } = status;
}
