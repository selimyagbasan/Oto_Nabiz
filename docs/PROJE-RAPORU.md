# OtoNabız — Dönem Projesi Raporu

**Ders:** Nesne Tabanlı Programlama  
**Proje:** OtoNabız — Araç Sağlık, Bakım ve Servis Takip Sistemi  
**Öğrenci:** Selim Yağbasan  
**Öğrenci numarası:** 250541111  
**Belge tarihi:** 4 Aralık 2026  
**Sürüm:** 1.1.0  
**Kaynak kodu:** [GitHub — selimyagbasan/Oto_Nabiz](https://github.com/selimyagbasan/Oto_Nabiz)

![Giriş ekranı](images/Login.png)

## 1. Özet ve amaç

OtoNabız, küçük otomobil servislerindeki müşteri, araç, bakım ve parça kayıtlarını tek bir sistemde toplar. Bir aracın geçmişte gördüğü işlemler, kullanılan parçalar ve ödenmemiş servis ücretleri izlenebilir. Aynı ağdaki personel merkezi kayıtlar üzerinde çalışır. Amaç; ilişkisel veritabanı kullanımını, nesne tabanlı programlamayı, DevExpress ile masaüstü arayüz geliştirmeyi ve yapay zekâ entegrasyonunu somut bir servis iş akışında birleştirmektir.

## 2. Kullanılan teknolojiler

| Katman | Teknoloji |
|---|---|
| Dil / platform | C#, .NET 10, Visual Studio 2026 |
| Arayüz | WinForms + DevExpress 26.1.5 (Grid, Navigation, Charts, Printing, Reporting) |
| Sunucu | ASP.NET Core Web API, ASP.NET Core Identity (bearer oturum) |
| Veritabanı | SQL Server (geliştirmede LocalDB, ağ kurulumunda SQL Server Express), Entity Framework Core 10.0.12 |
| Yapay zekâ | Google Gemini (`gemini-3.5-flash-lite`, OpenAI uyumlu uç) + çevrimdışı kural tabanlı yedek |
| Test | xUnit, geçici SQL veritabanları, DevExpress ekran render denemesi |
| Sürüm kontrolü | Git, GitHub |

## 3. Veritabanı ve mimari

[Mimari belgesi](MIMARI.md) ER, sınıf ve katman şemalarını içerir. Müşteri–araç, araç–servis, araç–bakım planı ve servis–kalem ilişkileri bire-çoktur. Parçanın kullanım geçmişi değiştirilemeyen stok hareketleriyle tutulur. Kullanıcı yönetiminde Identity tabloları kullanılır. EF Core migration dosyaları şemayı sıfırdan kurulabilir hâlde tanımlar; plaka, parça kodu ve stok isteği kimliği benzersiz indekslidir, negatif stok SQL kısıtıyla da engellenir.

Uygulama beş projeden oluşur: `Core` (alan sınıfları), `Contracts` (DTO), `Data` (EF Core), `Api` (iş kuralları ve REST uçları) ve `Desktop` (DevExpress istemci). Masaüstü istemci veritabanına doğrudan bağlanmaz; tüm işlemler yetki denetimli API üzerinden yapılır.

## 4. Nesne tabanlı programlama uygulamaları

| Kavram | Uygulama | Dosya |
|---|---|---|
| **Sınıf / nesne** | Her alan nesnesi ayrı dosyada: `Customer`, `Vehicle`, `Part`, `WorkOrder`, `MaintenancePlan`, `StockMovement` | `src/OtoNabiz.Core/*.cs` |
| **Kapsülleme** | `Part.Stock` yalnız `ChangeStock()` ile değişir (`private set`); `Vehicle.Plate` setter'ı plakayı normalleştirip doğrular; `Customer.Name` boş olamaz; `Mileage` negatif olamaz | `Part.cs`, `Vehicle.cs`, `Customer.cs` |
| **Kalıtım** | `Entity` soyut temel sınıfı (Id, Version) tüm varlıklarda; `ServisKalemi` → `ParcaKalemi`, `IscilikKalemi` | `Entity.cs`, `ServisKalemi.cs` |
| **Soyutlama** | `abstract ServisKalemi.TurAdi`; `abstract BulutAsistani`; `abstract ListPage<T>.LoadRows()` | `ServisKalemi.cs`, `AracAsistani.cs`, `ListPage.cs` |
| **Çok biçimlilik** | `TutarHesapla()` parça ve işçilikte farklı çalışır; servis toplamı `ITutarHesaplanabilir` üzerinden hesaplanır; DevExpress yerelleştiricilerinde `GetLocalizedString` override edilir | `WorkOrder.cs`, `TurkishLocalizers.cs` |
| **Arayüzler** | `IAracAsistani`, `IRepository<T>`, `IActivatable`, `ITutarHesaplanabilir`, `IVersionedDto`, `IPage`, `IApiClient` | `Interfaces.cs`, `Contracts.cs`, `IPage.cs`, `ApiClient.cs` |
| **Generic yapılar** | `EfRepository<T>`, `LoadOrCreate<T>`, `ListPage<T>` → `CrudPage<T>` / `TablePage<T>` | `EfRepository.cs`, `Workshop.cs`, `CrudPage.cs` |
| **Durum yönetimi** | `WorkOrder.Complete()`, `Cancel()`, `SetPaid()` geçersiz durum geçişlerini `BusinessException` ile reddeder | `WorkOrder.cs` |
| **Koleksiyonlar / LINQ** | Servis kalemleri, rapor gruplamaları, asistanın konu sözlüğü (`Dictionary<string, Func<...>>`) | `WorkshopController.cs`, `KayitOzetAsistani.cs` |

**Kullanılan tasarım desenleri:** Repository (`IRepository<T>`), Template Method (`BulutAsistani` istek akışını sabitler, alt sınıf yalnız sağlayıcıya özgü kısmı yazar), Decorator (`YedekliAsistan` birincil asistanı sarar, hata olursa yedeğe geçer), Factory (ana menüdeki her öğe `Func<IPage>` ile sayfa üretir) ve Middleware zinciri (`ErrorHandlingMiddleware`, `ActiveUserMiddleware`).

## 5. DevExpress arayüzü

- **AccordionControl** ile SVG simgeli, Türkçe arama kutulu yan menü; **XtraForm** pencereler; WXI teması.
- **GridControl**: sütun başlığı sürükleyerek gruplama, liste içi arama, alt satırda kayıt sayısı ve tutar toplamı, koşullu renklendirme (kritik stok, zamanı gelen bakım, açık ve ödenmemiş servis), Excel/PDF aktarma, şeritli baskı önizleme.
- **LayoutControl + DXValidationProvider**: tüm düzenleme pencereleri tek bir akıcı (fluent) `EditDialog` sınıfıyla oluşturulur; zorunlu alanlar simgeyle işaretlenir.
- **ChartControl**: aylık servis tutarı çubuk grafiği ve parça tutarı halka grafiği.
- **XtraReport**: servis özeti raporu, şeritli önizleme penceresinde yazdırılır.
- **AlertControl**: kayıt sonrası köşe bildirimleri.
- **Türkçeleştirme**: `Localizer`, `GridLocalizer` ve `BarLocalizer` sınıflarından türetilen yerelleştiriciler.

### Uygulama simgesi

Simge, logoyla aynı görsel dili kullanır: lacivert zemin, servisi temsil eden beyaz dişli ve aracın "nabzını" temsil eden turuncu çizgi. `scripts/New-AppIcon.ps1` ile 16–256 piksel arası yedi boyutta çizilip tek `.ico` dosyasında birleştirilir; 16/24 pikselde dişli yerine sade halka kullanılarak küçük boyutta da okunur kalması sağlanmıştır. Simge masaüstü uygulamasına, başlatıcıya ve kurulum paketine bağlıdır.

![Uygulama simgesi](images/AppIcon.png)

### Buzlu cam görünümü

Ana pencere, arkasında tamirhanenin yalnızca sezildiği bulanık bir görsel üzerinde yarı saydam "buzlu cam" kartlarla tasarlanmıştır. WinForms'ta canlı bulanıklaştırma olmadığından görsel (`scripts/New-Backdrop.ps1` ile kodla çizilip bulanıklaştırılan garaj kapısı, araç lifti, alet panosu ve takım dolabı sahnesi) önceden hazırlanır; her kart, formdaki konumuna denk gelen görsel parçasını çizip üzerine yarı saydam beyaz katman ekler (`Glass`, `BackdropPanel`, `GlassFillPanel`). Böylece görsel sabit kalır, kaydırma sırasında kartlar onun üzerinde kayar. DevExpress tablo ve grafikleri cam renginin ortalamasıyla boyanarak kartlarla bütünleşir; diyalog pencereleri okunabilirlik için normal temada kalır.

## 6. Uygulama ekranları

Görseller `tests/OtoNabiz.UiSmoke` aracıyla gerçek DevExpress formlarından, sentetik demo verisiyle otomatik üretilmiştir. Gerçek müşteri verisi kullanılmamıştır.

### Genel bakış

Modern analiz panellerindeki dört sütunlu kart ızgarası örnek alınarak tasarlanmıştır. Üst satırda son 12 ayın servis tutarı (önceki 12 aya göre değişim rozetiyle) ve atölyedeki araçların durum dağılımı; ikinci satırda son servisler ve en çok kullanılan parçalar; üçüncü satırda kritik stok, zamanı gelen bakım, ödenmemiş tutar ve parça/işçilik gelir dağılımı; en altta bu ayın performans göstergeleri yer alır. Kartlardaki bağlantılar ilgili ekranı açar. Tüm hesaplar arayüzden bağımsız `DashboardStats` sınıfındadır ve birim testleriyle doğrulanır; kart, rozet ve pay çubukları GDI+ ile çizilen yeniden kullanılabilir kontrollerdir (`DashCard`, `DeltaBadge`, `ShareBarList`).

![Genel bakış](images/Dashboard-full.png)

### Müşteriler, araç sağlık kartları ve servisler

Araç seçilerek servis geçmişi ve bakım planları açılır. Servis ekranında parça ve işçilik eklenir; tamamlanan kayıtların satırları kilitlenir.

![Müşteriler](images/Customers.png)

![Araçlar](images/Vehicles.png)

![Servis kayıtları](images/Orders.png)

### Parça stoku, bakım planları ve raporlar

Kullanılan parçalar servis tamamlanınca stoktan düşer. Rapor, servis tarihine göre tutarları ve ödeme tarihine göre tahsilatı ayırır.

![Parça envanteri](images/Parts.png)

![Bakım planları](images/Maintenance.png)

![Raporlar](images/Reports.png)

### Personel hesapları (yalnız yönetici)

![Personel hesapları](images/Users.png)

## 7. Yapay zekâ özelliği

Araç asistanı, seçilen otomobilin belirli tarih aralığındaki servis kayıtlarını ve açık bakım planlarını bağlam olarak kullanır. "Son bakımda ne yapıldı?", "Hangi parça tekrar değişti?", "Ödenmemiş tutar ne kadar?" gibi sorulara Türkçe yanıt verir. Asistan ayrı bir pencere değil, menüden açılan bir ekrandır (`AssistantPage`); soru Gönder düğmesi veya Ctrl+Enter ile gönderilir, yanıt beklenirken sohbet alanında bilgi satırı görünür.

- **Birincil sağlayıcı:** Google Gemini, OpenAI uyumlu uç üzerinden (`OpenAiUyumluAsistan`).
- **Yedek:** Anahtar yoksa, kota dolduysa (429) veya servis yanıt vermezse (503) `YedekliAsistan` kural tabanlı `KayitOzetAsistani`na geçer. Böylece sunumda internet olmasa da özellik çalışır; yanıtın kaynağı ekranda gösterilir.
- **Gizlilik:** Müşteri adı, telefon ve plaka modele gönderilmeden maskelenir. Model veritabanına yazamaz; tutarları uygulama hesaplar.
- **Anahtar güvenliği:** Anahtar yalnız sunucudaki Git dışı `appsettings.local.json` dosyasında veya ortam değişkenindedir; istemciye, depoya ve kurulum paketine girmez.

## 8. Karşılaşılan sorunlar ve çözümler

- **Aynı stok üzerinde eşzamanlı işlem:** Veritabanı işlemine bağlı uygulama kilidi (`sp_getapplock`) ve tek transaction kullanıldı. Son parçayı isteyen iki servisten yalnız biri tamamlanır.
- **Tekrar gönderilen istekler:** Tamamlanmış servis tekrar işlenince stok yeniden düşmez; stok girişlerinde benzersiz istek kimliği kullanılır.
- **Eski ekrandan veri güncelleme:** GUID sürüm alanı karşılaştırılır; kullanıcıya yenileme uyarısı verilir.
- **Türkçe ondalık ve sayı biçimi:** Doğrulama sınırları kültürden bağımsız okunur; çevrimdışı asistan sayıları sunucu dilinden bağımsız `tr-TR` biçimiyle yazar.
- **AI sağlayıcı değişikliği:** İlk denenen model yeni kullanıcılara kapatılmıştı; sağlayıcıya bağımlılık `IAracAsistani` arayüzüyle soyutlandığından yalnız yapılandırma değiştirildi ve çevrimdışı yedek eklendi.
- **Güvenlik açığı bulunan bağımlılık:** `System.Security.Cryptography.Pkcs` geçişli paketindeki bilinen açık, güncel sürüm doğrudan referansla giderildi; `dotnet list package --vulnerable` temiz.
- **Gizli anahtarın yayın paketine girmesi:** Web SDK tüm JSON dosyalarını çıktıya kopyaladığından `appsettings.local.json` proje dosyasında yayından hariç tutuldu.
- **Saydamlık sınırı:** WinForms ve DevExpress kontrolleri gerçek saydamlığı desteklemediğinden cam efekti, önceden bulanıklaştırılmış görselin konuma göre parça parça çizilmesiyle elde edildi.
- **Arayüzde takılma:** Cam tema eklendikten sonra ekran geçişleri 1–1,5 saniye sürüyordu. Tahmin yerine ölçüm yapan bir hız modu (`UiSmoke --perf`) yazıldı; saydam alt kontrollerin cam yüzeyi tüm sayfa boyutunda tekrar tekrar çizdirdiği, liste zemininin tamponsuz ikinci kez çizildiği ve tablonun her ayar değişiminde yeniden yerleştiği bulundu. Çizim yalnız yenilenen bölgeyle sınırlandı, tablo ayarları tek seferde uygulandı; ekran açılışı 100–230 ms'ye indi. Ölçümler [doğrulama belgesindedir](DOGRULAMA.md).
- **Güncel güvenlik uyarısı:** `Microsoft.Extensions.Identity.Core` 10.0.12 için yayımlanan uyarılar, Identity ve EF Core paketlerinin 10.0.16 sürümüne yükseltilmesiyle giderildi.
- **Ekran yerleşimi:** Otomatik ekran görüntüleri incelenerek kesilen sütunlar (içeriğe göre genişlik + yatay kaydırma), İngilizce kalan menü araması ve giriş kartı konumu düzeltildi.

## 9. Testler ve sonuç

`dotnet test tests/OtoNabiz.Tests` ile **36 otomatik test** geçici SQL Server veritabanlarında çalışır ve tamamı başarılıdır. Testler; iş akışını, rol denetimini, stok tutarlılığını, fiyat geçmişini, plaka/ad doğrulamasını, servis durum geçişlerini, çevrimdışı asistanı, yedeğe geçişi ve yedekten geri yüklemeyi kapsar. Ayrıntılar [doğrulama belgesindedir](DOGRULAMA.md).

Sonuç olarak föydeki beklentiler karşılanmıştır: C# WinForms + DevExpress arayüz, Access dışı ilişkisel veritabanı (SQL Server), tüm ana kayıtlar için CRUD, nesne tabanlı tasarım, yapay zekâ entegrasyonu ve GitHub üzerinde sürüm kontrolü.

## 10. Canlı demo akışı (yaklaşık 7 dakika)

1. Yönetici hesabıyla giriş yapın; genel bakış kartlarını ve grafiği açıklayın.
2. Bir müşteri ve otomobil ekleyin; hatalı plakada doğrulama mesajını gösterin.
3. Bir parça kartına stok girişi yapın.
4. Servis kaydı açın; parça ve işçilik ekleyip toplamı gösterin.
5. Servisi tamamlayın; stok düşümünü ve hareket geçmişini gösterin; servis özetini yazdırma önizlemesinde açın.
6. Servisi ödendi işaretleyin, bir sonraki bakım tarihini/km'sini girin.
7. Raporlar ekranında grafikleri ve Excel/PDF aktarmayı gösterin.
8. Araç asistanına soru sorun (internet yoksa çevrimdışı özet devreye girer).

## 11. Kapsam sınırları

Tek servis işletmesi ve otomobiller hedeflenmiştir. E-fatura, muhasebe, mobil uygulama, çevrimdışı senkronizasyon, otomatik araç teşhisi ve canlı kilometre bağlantısı kapsam dışıdır. Sağlık kartı yalnız girilmiş kayıtlara dayanır. DevExpress lisans erişimi ve gerçek ağın TLS yapılandırması kurulumun ön koşullarıdır.

## 12. Yapay zekâ kullanım beyanı

Bu projenin geliştirilmesinde yapay zekâ destekli araçlardan; kod üretimi, yeniden düzenleme (refactoring), test tasarımı, hata ayıklama ve dokümantasyon taslağı için yararlanılmıştır. Mimari kararlar, gereksinimlerin belirlenmesi, ekranların denetimi ve teslim sorumluluğu öğrenciye aittir; kod öğrenci tarafından incelenmiş ve açıklanabilir durumdadır.

## Kaynaklar

- Dersin Dönem Projesi Föyü.
- [DevExpress WinForms belgeleri](https://docs.devexpress.com/WindowsForms/)
- [DevExpress yerelleştirme](https://docs.devexpress.com/WindowsForms/1866/build-an-application/localization)
- [Entity Framework Core](https://learn.microsoft.com/ef/core/)
- [ASP.NET Core Identity](https://learn.microsoft.com/aspnet/core/security/authentication/identity)
- [Gemini API — OpenAI uyumluluğu](https://ai.google.dev/gemini-api/docs/openai)
- [Gemini API — kota sınırları](https://ai.google.dev/gemini-api/docs/rate-limits)
