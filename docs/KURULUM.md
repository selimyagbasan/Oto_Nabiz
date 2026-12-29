# Yerel ağ kurulumu ve işletim

## Geliştirme ile servis kurulumu farkı

`Start-LocalDemo.ps1` tek bilgisayarlık LocalDB demosudur. Gerçek yerel ağ kullanımında SQL Server Express ve sürekli açık kalan ana bilgisayar kullanılır. İstemciler yalnız API'ye bağlanır; SQL ağ portu açılması gerekmez.

## Tek bilgisayara setup ile kurulum

1. .NET 10 ASP.NET Core Runtime ile Desktop Runtime ve SQL Server LocalDB kurulu olmalıdır (Visual Studio ile birlikte gelir).
2. `https://localhost` sertifikasına güvenilmiyorsa bir kez `dotnet dev-certs https --trust` çalıştırın (.NET SDK gerekir).
3. `OtoNabizKurulum_v1.1.0.exe` dosyasını çalıştırın. Setup, LocalDB bağlantısını `server/appsettings.local.json` dosyasına yazar; dosya varsa dokunmaz.
4. Uygulamayı açın. Veritabanı yoksa **İlk kurulum** penceresi `yonetici` hesabının parolasını sorar ve veritabanını oluşturur. İstenirse örnek kayıtlar da eklenir. Var olan veritabanı değişmez.

## Ana bilgisayar

1. Windows'a .NET 10 ASP.NET Core Runtime ve SQL Server Express kurun. SQL veritabanını aynı bilgisayarda tutun.
2. `scripts/Publish.ps1` ile oluşturulan `artifacts/server` klasörünü ana bilgisayara taşıyın.
3. Sunucu sürecine `ConnectionStrings__OtoNabiz` bağlantı dizesi verin. Entegre Windows kimliği tercih edin. İlk şema kurulum kimliğine veritabanı oluşturma yetkisi gerekir; günlük servis hesabına yalnız uygulama veritabanındaki gerekli okuma/yazma ve `sp_getapplock` erişimini verin.
4. `Bootstrap__UserName` ve `Bootstrap__Password` ile ilk yönetici hesabını belirleyin. `OtoNabiz.Api.exe --initialize` komutunu çalıştırın. Parolayı ardından süreç ayarlarından kaldırın. Normal başlatmada migration otomatik çalıştırılmaz.
5. Sunucu adıyla eşleşen SAN içeren bir TLS sertifikası kullanın. Sertifikanın kökünü istemcilerin güven deposuna kurum politikasına göre yükleyin. Özel anahtarı sadece sunucu servis hesabı okuyabilsin.
6. `ASPNETCORE_URLS=https://0.0.0.0:7243`, `Kestrel__Certificates__Default__Path` ve `Kestrel__Certificates__Default__Password` değerlerini sunucu sürecinde tanımlayın. Bu ayarları Git'e koymayın. `AllowedHosts` değerini sunucunun DNS adı/IP'siyle sınırlayın.
7. Windows Güvenlik Duvarı'nda yalnız özel yerel ağ için TCP 7243 gelen bağlantısına izin verin. İnternet yönlendiricisinde port yönlendirme yapmayın.
8. API'yi Windows hizmeti olarak kayıtlı düşük yetkili bir servis hesabıyla çalıştırabilirsiniz; uygulamada Windows Service desteği vardır. Hizmet çalışma hesabının SQL erişimini ve uygulamanın `keys` klasörü yazma iznini kontrol edin. Veri koruma anahtarlarını koruyun; istemcilere kopyalamayın.
9. AI kullanımı için Gemini anahtarı yalnız sunucuda, `Ai__ApiKey` ortam değişkeni veya exe yanındaki `appsettings.local.json` (`{"Ai":{"ApiKey":"..."}}`) ile tanımlanır. Bu dosya yayın paketine otomatik girmez. Anahtar yoksa asistan çevrimdışı özet moduyla çalışır.

Uygulama sertifika denetimini kapatmaz. `localhost` geliştirme sertifikası başka bilgisayardan erişim için uygun değildir. Hatalı sertifikada istemci bağlantısı başarısız olur.

## İstemci bilgisayarlar

.NET 10 Desktop Runtime kurun. `artifacts/desktop` klasörünü kopyalayın ve `OtoNabiz.Desktop.exe` dosyasını açın. Sunucu adresini `OTONABIZ_SERVER` ortam değişkeniyle veya exe yanındaki `client.settings.json` (`{"server":"https://SUNUCU-ADI:7243"}`) dosyasıyla verin. Yönetici personel hesaplarını uygulamadan oluşturur. İstemcilere SQL parolası veya AI anahtarı verilmez.

## İki bilgisayarla kabul denemesi

- Aynı servis kaydını iki istemcide açın. Birinde düzenleyin; diğerinde eski sürümle kaydetme denemesi çakışma uyarısı vermeli.
- Stoku 1 olan parçayı iki farklı açık servise ekleyin. İki istemcide aynı anda tamamlayın. Yalnız bir servis tamamlanmalı.
- İstemcinin ağını kesin. Kaydetme işleminde başarı mesajı verilmemeli. Yeniden bağlanınca listeyi yenileyerek sonucu kontrol edin.
- İnternet bağlantısını kesin, yerel ağı açık bırakın. AI hata verirken servis kaydı ve stok işlemleri çalışmalı.
- Personel hesabıyla yöneticiye özel stok düzeltme ve kullanıcı yönetimi işlemlerinin kullanılamadığını kontrol edin.

## Yedekleme ve geri yükleme

Her gün SQL Server Management Studio'da uygulama veritabanına sağ tıklayıp Tasks → Back Up yoluyla tam yedek alın. Yedeği şifreli, erişimi sınırlı ayrı bir konumda tutun. Yedeğin sunucu hesabınca yazılabilir olması gerekir. Yedekler müşteri verisi içerir; depoya yüklemeyin.

Geri yüklemeyi önce farklı adlı bir deneme veritabanında yapın: Databases → Restore Database → Device. `Restore As` adını yeni bir test adı yapın; dosya hedeflerini ayrı MDF/LDF dosyalarına yönlendirin. Canlı veritabanının üzerine yazmayın. Test API'sinin bağlantısını bu kopyaya yönlendirip müşteri/araç sayısı, servis toplamları ve stok hareketlerini karşılaştırın. Başarılı testin tarihini kaydedin.

Güncelleme öncesi yedek alın, istemcileri kapatın, yeni sunucu paketinde `--initialize` ile migration uygulayın ve sonra sunucuyu başlatın. Paket, migration geçmişi ve son başarılı yedeği birlikte saklayın. Ana sunucu veya SQL durmuşsa çevrimdışı veri girişi yapılamaz.
