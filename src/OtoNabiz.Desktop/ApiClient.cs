using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>
/// Ekranların sunucuyla konuşma sözleşmesi. Sayfalar somut sınıfa değil bu arayüze bağlıdır;
/// böylece test veya farklı bir iletişim katmanı kolayca takılabilir.
/// </summary>
public interface IApiClient
{
    MeResponse? User { get; }
    bool Admin { get; }
    Task<T> Get<T>(string path);
    Task<int> Save(string path, object body, bool update = false);
    Task<int> Delete(string path, Guid version);
    Task<T> Send<T>(HttpMethod method, string path, object? body = null);
}

/// <summary>Sunucuya HTTPS üzerinden JSON istekleri gönderir ve hata yanıtlarını Türkçe mesaja çevirir.</summary>
public sealed class ApiClient : IApiClient, IDisposable
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(65);
    private readonly HttpClient http;
    private readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web);
    private Uri? server;

    public ApiClient(HttpClient? client = null) => http = client ?? new HttpClient { Timeout = RequestTimeout };

    public MeResponse? User { get; private set; }
    public bool Admin => User?.Role == "Admin";

    public void Connect(string address)
    {
        var uri = new Uri(address.TrimEnd('/') + "/");
        if (uri.Scheme != Uri.UriSchemeHttps) throw new InvalidOperationException("Sunucu adresi https:// ile başlamalıdır.");
        server = uri;
        http.DefaultRequestHeaders.Authorization = null;
        User = null;
    }

    public async Task Login(string name, string password)
    {
        var token = await Send<TokenResponse>(HttpMethod.Post, "api/auth/login", new LoginRequest(name, password));
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        User = await Get<MeResponse>("auth/me");
    }

    public Task<T> Get<T>(string path) => Send<T>(HttpMethod.Get, "api/" + path);

    public Task<int> Save(string path, object body, bool update = false) =>
        Send<int>(update ? HttpMethod.Put : HttpMethod.Post, "api/" + path, body);

    public Task<int> Delete(string path, Guid version) => Send<int>(HttpMethod.Delete, $"api/{path}?version={version}");

    public async Task<T> Send<T>(HttpMethod method, string path, object? body = null)
    {
        try
        {
            var baseAddress = server ?? http.BaseAddress ?? throw new InvalidOperationException("Sunucu adresi seçilmedi.");
            using var request = new HttpRequestMessage(method, new Uri(baseAddress, path));
            if (body != null) request.Content = JsonContent.Create(body, body.GetType(), options: json);

            using var response = await http.SendAsync(request);
            var text = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode) throw new InvalidOperationException(ErrorMessage(response.StatusCode, text));
            if (response.StatusCode == HttpStatusCode.NoContent) return default!;
            return JsonSerializer.Deserialize<T>(text, json) ?? throw new InvalidOperationException("Sunucu boş yanıt döndürdü.");
        }
        catch (HttpRequestException)
        {
            throw new InvalidOperationException("Sunucuya ulaşılamadı. İşlem başarılı sayılmadı; bağlantıyı kontrol edip listeyi yenileyin.");
        }
        catch (TaskCanceledException)
        {
            throw new InvalidOperationException("Yanıt süresi aşıldı. İşlemin durumunu listeyi yenileyerek kontrol edin.");
        }
    }

    /// <summary>Sunucunun "detail" veya doğrulama "errors" alanından kullanıcıya gösterilecek mesajı çıkarır.</summary>
    private static string ErrorMessage(HttpStatusCode status, string body)
    {
        var message = status switch
        {
            HttpStatusCode.Unauthorized => "Oturum geçersiz veya süresi dolmuş. Yeniden giriş yapın.",
            HttpStatusCode.Forbidden => "Bu işlem için yönetici yetkisi gerekli.",
            HttpStatusCode.TooManyRequests => "İstek sınırına ulaşıldı. Biraz sonra tekrar deneyin.",
            _ => "İşlem kaydedilemedi."
        };
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("detail", out var detail)) return detail.GetString() ?? message;
            if (doc.RootElement.TryGetProperty("errors", out var errors))
                return string.Join("\n", errors.EnumerateObject().SelectMany(x => x.Value.EnumerateArray().Select(v => v.GetString())));
        }
        catch (JsonException)
        {
            // Yanıt JSON değilse genel mesaj kullanılır.
        }
        return message;
    }

    public void Dispose() => http.Dispose();
}
