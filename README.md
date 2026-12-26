# OtoNabız

**Araç sağlık, bakım ve servis takip sistemi.** Küçük otomobil servisleri için C# / DevExpress Windows masaüstü uygulaması. Aynı ağdaki istemciler merkezi ASP.NET Core API ve SQL Server veritabanını kullanır.

| | |
|---|---|
| **Geliştirici** | Selim Yağbasan |
| **Öğrenci numarası** | 250541111 |
| **Ders** | Nesne Tabanlı Programlama — Dönem Projesi |
| **Sürüm** | 1.1.0 |

![Giriş ekranı](docs/images/Login.png)

## Hızlı başlangıç: tek bilgisayarda demo

Gerekenler: Windows, .NET 10 SDK, SQL Server LocalDB (Visual Studio ile), DevExpress 26.1.5 WinForms paketlerine erişim. DevExpress lisansı/denemesi kullanıcının hesabına bağlıdır; depoda ticari paketler dağıtılmaz.

1. `OtoNabiz.sln` dosyasını Visual Studio 2026 ile açın.
2. PowerShell'de proje klasöründe `./scripts/Start-LocalDemo.ps1 -SeedDemo` çalıştırın. Sertifika güveni için Windows onayı çıkabilir. İlk yönetici parolasını kendiniz belirleyin. Mevcut veritabanında bu adım eski parolayı değiştirmez.
3. İkinci terminalde `./scripts/Start-Desktop.ps1` çalıştırın.
4. Sunucu `https://localhost:7243`, kullanıcı `yonetici`, parola kurulumda belirlediğiniz değerdir.

Demo kayıtları sentetiktir. Örnek araçta bir açık servis, üç geçmiş servis, iki parça ve bir bakım planı bulunur. Demo oluşturma sadece müşteri tablosu boşken uygulanır. Sunucu terminalini kapatırsanız istemci bağlantısı kesilir.

Bu bilgisayarda ilk kurulum ve yayınlama tamamlandıysa `./scripts/Open-Demo.ps1` sunucuyu gerektiğinde arka planda başlatır ve uygulamayı açar. İlk oturum bilgileri yalnız yerel `FirstRun.local.json` dosyasında bulunur; bu dosya Git dışında tutulur.

## Giriş ekranı ve tek tıkla başlatma

- Personel girişi `src/OtoNabiz.Desktop/LoginForm.cs` içindedir. Arka plan ve logo `src/OtoNabiz.Desktop/Assets/` klasöründedir (`login_bg.jpg`, `logo.png`); dosyalar silinirse yedek görünüm kullanılır.
- Sunucu adresi giriş ekranında görünmez: `OTONABIZ_SERVER` ortam değişkeni, exe yanındaki `client.settings.json` (`{"server":"https://..."}`) veya `https://localhost:7243` sırasıyla kullanılır.
- Veritabanı bağlantı dizesi depoda tutulmaz. `Start-LocalDemo.ps1` ilk çalıştırmada Git dışındaki `src/OtoNabiz.Api/appsettings.local.json` dosyasına yazar (farklı sunucu için `-SqlServer`, `-Database`). `artifacts/launcher/OtoNabiz.exe` veya kurulu sürüm için bu dosyayı `OtoNabiz.Api.exe` yanına kopyalayın ya da `ConnectionStrings__OtoNabiz` ortam değişkenini tanımlayın.
- Yönetici parolası unutulursa `./scripts/Reset-Password.ps1` yeni parolayı sorar ve `yonetici` hesabına uygular (başka hesap için `-UserName ad`). Kayıtlar değişmez.
- Uygulama simgesi `assets/otonabiz.ico` (masaüstü, başlatıcı ve kurulumda kullanılır); `./scripts/New-AppIcon.ps1 -OutDir assets` ile yeniden üretilebilir.
- `./scripts/Publish.ps1` sonrası `artifacts/launcher/OtoNabiz.exe` sunucuyu gerekirse başlatır ve uygulamayı açar (`--keep-server` sunucuyu açık bırakır).

## Özellikler

- Müşteri ve otomobil kartları; arama, filtreleme, aktif/pasif durumu.
- Servis kabul, parça/işçilik satırları, geçmiş fiyatların korunması.
- Tek işlem içinde servis tamamlama ve stok düşümü; tekrar gönderime karşı koruma.
- Stok girişleri, yöneticiye özel düzeltmeler ve hareket geçmişi.
- Tarih veya kayıtlı kilometreye dayalı bakım planları.
- Servis tutarı / tahsilat raporları, DevExpress grafikleri (çubuk + halka) ve parça kullanım PDF/Excel çıktısı.
- DevExpress XtraReport ile yazdırılabilir servis özeti (fatura değildir).
- Araç ve tarih aralığına bağlı, yalnızca kayıt okuyan yapay zekâ asistanı (Gemini; bağlantı yoksa çevrimdışı özet). Ana pencerede bir ekran olarak açılır; Ctrl+Enter ile soru gönderilir.
- Identity parola hashleme, giriş kilidi, sunucuda rol denetimi ve sürüm çakışması kontrolü.

## DevExpress arayüzü

- **Buzlu cam teması:** bulanık tamirhane arka planı (`Assets/workshop_bg.jpg`, `scripts/New-Backdrop.ps1`) üzerinde yarı saydam kartlar (`Glass.cs`).
- **AccordionControl** menü (SVG simgeler, Türkçe arama kutusu), **XtraForm** pencereler ve WXI teması.
- **GridControl**: gruplama alanı, arama satırı, alt toplam (kayıt sayısı / tutar), koşullu renklendirme (kritik stok, zamanı gelen bakım, ödenmemiş servis), Excel/PDF aktarma ve şeritli baskı önizleme.
- **LayoutControl + DXValidationProvider** ile düzenleme pencereleri ve alan doğrulaması.
- **ChartControl** çubuk ve halka grafikleri, **AlertControl** bildirimleri, **XtraReport** servis özeti.
- `Localizer`, `GridLocalizer` ve `BarLocalizer` sınıflarından türetilen Türkçe yerelleştiriciler.

## AI kurulumu

Asistan, Google Gemini'yi OpenAI uyumlu uç üzerinden kullanır (`gemini-3.5-flash-lite`). Anahtar **yalnız sunucuda** durur:

1. `src/OtoNabiz.Api/appsettings.local.json` dosyasını oluşturun:
   ```json
   { "Ai": { "ApiKey": "ANAHTARINIZ" } }
   ```
   Bu dosya `.gitignore` (`*.local.json`) ile Git dışındadır ve proje ayarıyla derleme/yayın çıktısına kopyalanmaz.
2. Kurulu sunucuda aynı değeri `Ai__ApiKey` ortam değişkeniyle veya exe yanına koyacağınız `appsettings.local.json` ile verin.

`Ai__Endpoint` ve `Ai__Model` ile OpenAI uyumlu başka bir sağlayıcıya geçilebilir. Anahtar yoksa, kota dolduysa (429) veya servis yanıt vermezse (503) `YedekliAsistan` otomatik olarak kural tabanlı **çevrimdışı özet** asistanına geçer; yanıtın kaynağı sohbet ekranında gösterilir. Müşteri kimlik alanları otomatik bağlama dahil edilmez; bilinen müşteri adı, telefon ve plaka metinlerden de maskelenir. Kullanıcı serbest metne ek kişisel bilgi yazmamalıdır. Sohbet oturumda tutulur; veritabanına kaydedilmez. Araç/tarih değişince geçmiş temizlenir. En fazla 20 servis ve sınırlı sohbet bağlamı gönderilir; daha büyük aralıkta daraltma istenir. Asistan mekanik teşhis veya otomatik işlem yapmaz.

## Yapı ve iş kuralları

- `src/OtoNabiz.Core`: alan nesneleri (her biri ayrı dosyada), `ServisKalemi` kalıtımı, arayüzler (`IActivatable`, `ITutarHesaplanabilir`, `IRepository<T>`), stok kuralları.
- `src/OtoNabiz.Contracts`: istek/yanıt sözleşmeleri (`IVersionedDto`), girdi doğrulamaları.
- `src/OtoNabiz.Data`: EF Core, Identity, generic `EfRepository<T>`, sürümlü veritabanı geçişleri.
- `src/OtoNabiz.Api`: iş akışları (`Workshop`), yetkiler, raporlar, hata ara katmanı, AI asistanları.
- `src/OtoNabiz.Desktop`: DevExpress ekranları (`ListPage<T>` → `CrudPage<T>` / `TablePage<T>`), `IApiClient`.
- `src/OtoNabiz.Launcher`: sunucuyu gerekirse başlatıp uygulamayı açan başlatıcı.
- `tests`: SQL Server üzerinde birim/kabul testleri ve gerçek ekranları oluşturan render denemesi.

### Nesne tabanlı programlama özeti

| Kavram | Örnek |
|---|---|
| Kapsülleme | `Part.Stock` dışarıdan değiştirilemez, yalnız `ChangeStock`; `Vehicle.Plate` ve `Customer.Name` setter'da doğrulanır |
| Kalıtım | `Entity` → tüm varlıklar; `ServisKalemi` → `ParcaKalemi`, `IscilikKalemi`; `BulutAsistani` → `OpenAiUyumluAsistan` |
| Soyutlama | `abstract ServisKalemi.TurAdi`, `abstract BulutAsistani`, `abstract ListPage<T>.LoadRows()` |
| Çok biçimlilik | `TutarHesapla()` override; `IAracAsistani` uygulamaları; yerelleştirici `GetLocalizedString` override'ları |
| Arayüzler | `IAracAsistani`, `IRepository<T>`, `IActivatable`, `ITutarHesaplanabilir`, `IPage`, `IApiClient`, `IVersionedDto` |
| Generic | `IRepository<T>`/`EfRepository<T>`, `ListPage<T>`, `CrudPage<T>`, `TablePage<T>`, `LoadOrCreate<T>` |
| Tasarım desenleri | Repository, Template Method (`BulutAsistani`), Decorator (`YedekliAsistan`), Factory (menü öğeleri) |

Açık servis stok ayırmaz. Tamamlandığında parçalar tüketilir. SQL işlemine ait uygulama kilidi tüm kısa yazmaları sıralar; bu tercih küçük servis hacmi için tutarlılığı önceliklendirir. GUID sürüm alanı eski ekran verisinin sessizce yeni veriyi ezmesini engeller. Tamamlanmış servis satırları kilitlenir; ödeme durumu değiştirilebilir. İptal yalnız açık serviste mümkündür. Stok hareketleri değiştirilmez; düzeltme ayrı hareket olarak eklenir.

Raporlarda servis toplamı servis tarihine, tahsilat toplamı mevcut `PaidAt` tarihine göre hesaplanır. Ödeme iptal edilirse tahsilat kaydından çıkar; bu basit ödeme işaretlemesidir, muhasebe defteri değildir. Sağlık kartı keyfi sağlık puanı üretmez. Bakım eşiklerini servis personeli girer.

## Test ve dağıtım

`dotnet test tests/OtoNabiz.Tests` (36 test) geçici `OtoNabizTest_*` SQL veritabanında çalışır ve yalnız kendi veritabanını sonunda siler. Varsayılan SQL LocalDB; farklı bir SQL Server için `OTONABIZ_TEST_SERVER` ayarlanabilir (Windows kimlik doğrulaması). LocalDB'ye erişebilen kullanıcı hesabından çalıştırın.

`dotnet run --project tests/OtoNabiz.UiSmoke -- docs/images` gerçek DevExpress ekranlarını test API'si ve SQL verisiyle açıp PNG oluşturur; ekranları masaüstü dışında konumlandırır. Canlı iki bilgisayar veya canlı AI bağlantısı testi yerine geçmez.

`./scripts/Publish.ps1` kabul testlerinden sonra `artifacts/server` ve `artifacts/desktop` klasörlerini üretir. Hedef bilgisayarda .NET 10 ASP.NET Core Runtime ve .NET 10 Desktop Runtime bulunmalıdır.

- [Yerel ağ kurulum ve yedekleme](docs/KURULUM.md)
- [Mimari, ER ve API](docs/MIMARI.md)
- [Proje raporu ve demo akışı](docs/PROJE-RAPORU.md)
- [Doğrulama sonuçları](docs/DOGRULAMA.md)

## GitHub ve akademik teslim

Kaynak kodu anlamlı commit'lerle [GitHub deposunda](https://github.com/selimyagbasan/Oto_Nabiz) tutulur. Teslim için öğretmene depo erişimi verilir. API anahtarı, bağlantı parolaları ve `*.local.json` dosyaları depoya eklenmez.

Bu uygulamanın geliştirilmesinde yapay zekâ destekli kod üretimi ve hata giderme kullanılmıştır; ayrıntılar [proje raporunun](docs/PROJE-RAPORU.md) "Yapay zekâ kullanım beyanı" bölümündedir.

© 2026 Selim Yağbasan — 250541111
