# Doğrulama kaydı

Tarih: 13 Aralık 2026 (sürüm 1.1.0). Kontroller bu geliştirme bilgisayarında yapılmıştır.

## Doğrulananlar

- Tüm çözüm (API, Core, Data, Contracts, Desktop, Launcher, testler) sıfır hata ve sıfır uyarıyla derlendi.
- Gerçek yerel HTTPS sunucusu başlatıldı; yönetici girişi ve ana sayfa isteği ağ üzerinden doğrulandı; masaüstü giriş ekranı açıldı.
- 36 otomatik test başarılı: 0 başarısız, 0 atlanan (birim testleri: plaka/ad doğrulaması, birim kontrolü, servis durum geçişleri, çevrimdışı asistan, yedeğe geçiş).
- EF Core modelinde bekleyen değişiklik yok: testler migration ile kurulan veritabanında çalışır.
- Testler gerçek SQL Server LocalDB üzerinde geçici, ayrı veritabanlarında çalıştı.
- İki paralel istemcinin son parçayı tüketme yarışı: bir başarı, bir stok çakışması.
- Tekrarlanan servis tamamlama ve stok girişinin ikinci hareket üretmemesi.
- Eksik ikinci parçada işlemin tamamının geri alınması.
- Geçmiş fiyatın korunması, tamamlanmış satırların kilitlenmesi ve eski sürümün reddedilmesi.
- Personelin parça fiyatı ve stok düzeltmesi işlemlerinde reddedilmesi; anonim erişimin engellenmesi.
- Müşteri → araç → parça → stok → servis → parça/işçilik → ödeme → bakım uçtan uca akışı.
- Türkçe bölge ayarında kesirli litre miktarları ve ücret toplamları.
- SQL yedeği alma, checksum doğrulama, ayrı adlı veritabanına geri yükleme; servis sayısı ve stok toplamını karşılaştırma.
- AI bağlamında müşteri kimlik alanlarının dışlanması; anahtar eksikliği ve kota hatasında çevrimdışı asistana geçiş.
- Gemini anahtarı ve `gemini-3.5-flash-lite` modeliyle canlı Türkçe yanıt alındı. Anahtar yalnız Git dışı `appsettings.local.json` dosyasındadır; yayın çıktısında bulunmadığı kontrol edildi.
- Giriş ekranı ve 8 ana ekran test sunucusu ve SQL verileriyle açılıp PNG olarak oluşturuldu; görseller incelenip kesilen sütun ve İngilizce metinler düzeltildi.
- `dotnet list package --vulnerable --include-transitive`: `System.Security.Cryptography.Pkcs` ve Identity/EF Core (10.0.16) güncellemelerinden sonra bilinen açık yok.

Test kaydı yeniden üretimi: `dotnet test tests/OtoNabiz.Tests --logger trx`. Test veritabanları yalnız bu çalıştırma için oluşturulur ve sonra silinir. Ekran denemesi: `dotnet run --project tests/OtoNabiz.UiSmoke -- docs/images`.

## Arayüz hız ölçümü

Ana pencere ekranda açılarak her ekran için sayfa açılışı, tam yeniden çizim, kaydırma ve pencere boyutlandırma süreleri ölçüldü (`dotnet run --project tests/OtoNabiz.UiSmoke -- --perf`). Cam tema ve tablo yüklemesindeki darboğazlar giderildikten sonraki değerler:

| Ölçüm | Önce | Sonra |
|---|---|---|
| Liste ekranı açılışı (Müşteriler, Servisler, Parçalar…) | 1.000–1.500 ms | 100–230 ms |
| Ekranın tamamen yeniden çizilmesi | 160–190 ms | 20–30 ms |
| Pencere boyutlandırma (adım başına) | 165 ms | 55 ms |
| Genel bakışta kaydırma (adım başına) | 50 ms | 30 ms |

Sunucu yanıtları ölçüm sırasında 15–130 ms arasındaydı; yavaşlığın kaynağı arayüz çizimiydi. Bulunan nedenler: saydam alt kontrollerin cam yüzeyi her seferinde tüm sayfa boyutunda yeniden çizdirmesi, liste sayfası zemininin tamponsuz ikinci kez çizilmesi ve tablonun her ayar değişiminde yeniden yerleşmesi. Genel bakışın uygulama açıldıktan sonraki ilk gösterimi (yaklaşık 1,6 sn) DevExpress bileşenlerinin ilk derlenmesinden kaynaklanır; yayın paketinde ReadyToRun ile kısaltılmıştır.

## Gerçek ortamda tamamlanacaklar

- İki ayrı fiziksel bilgisayarda SQL Server Express / TLS / güvenlik duvarı kurulumu ve ağ kesintisi denemesi. Paralel istemci testi tek bilgisayardaki test sunucusunda yapılmıştır.
- Gemini ücretsiz kotasının uzun süreli kullanımda izlenmesi. Otomatik testlerde AI taklit yanıtları kullanılmıştır; bunlar gerçek model yanıtı olarak sunulmamıştır.
- Fiziksel yazıcı çıktısı ve gerçek servis verisiyle kullanıcı kabulü.
- Öğretmene GitHub depo erişiminin teslim öncesi verilmesi.
