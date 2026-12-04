# Mimari ve veri tasarımı

```mermaid
flowchart LR
    A[DevExpress Windows istemcileri] -->|HTTPS + bearer oturumu| B[ASP.NET Core API]
    B --> C[Workshop iş kuralları]
    C --> D[EF Core / SQL Server]
    B --> E[IAracAsistani / YedekliAsistan]
    E -->|Sunucudaki anahtar| F[Gemini API]
    E -->|429 / 503 / anahtar yok| G[KayitOzetAsistani - çevrimdışı]
```

```mermaid
erDiagram
    CUSTOMER ||--o{ VEHICLE : owns
    VEHICLE ||--o{ WORK_ORDER : history
    VEHICLE ||--o{ MAINTENANCE_PLAN : scheduled
    WORK_ORDER ||--o{ SERVICE_LINE : contains
    PART ||--o{ SERVICE_LINE : used_by
    PART ||--o{ STOCK_MOVEMENT : ledger
    WORK_ORDER o|--o{ STOCK_MOVEMENT : consumes
```

Identity kullanıcı ve rol tabloları bu iş tablolarından ayrıdır. `CreatedBy` işlem anındaki kullanıcı adını saklar. Varlıklar tamsayı kimlik ve GUID sürüm alanı taşır. Plaka, parça kodu ve stok isteği kimliği için benzersiz indeksler bulunur. Stokta negatif değer ve servis satırında geçersiz miktar SQL kısıtlarıyla da reddedilir. Tarih-saat damgaları `DateTimeOffset`, servis/bakım günleri tarih olarak tutulur. Para hesaplarında `decimal` kullanılır, satır tutarı iki ondalığa yuvarlanır. Adet tam sayı, litre üç ondalık olabilir.

```mermaid
classDiagram
    class Entity {
      <<abstract>>
      +int Id
      +Guid Version
    }
    Entity <|-- Customer
    Entity <|-- Vehicle
    Entity <|-- Part
    Entity <|-- WorkOrder
    Entity <|-- ServisKalemi
    Entity <|-- MaintenancePlan
    ServisKalemi <|-- ParcaKalemi
    ServisKalemi <|-- IscilikKalemi
    IActivatable <|.. Customer
    IActivatable <|.. Vehicle
    IActivatable <|.. Part
    ITutarHesaplanabilir <|.. ServisKalemi
    ITutarHesaplanabilir <|.. WorkOrder
    class Part {
      +decimal Stock
      +ChangeStock(decimal delta)
    }
    class ServisKalemi {
      <<abstract>>
      +string TurAdi
      +decimal Quantity
      +decimal UnitPrice
      +TutarHesapla() decimal
    }
    class WorkOrder {
      +Complete()
      +Cancel()
      +SetPaid(bool paid)
    }
    class IRepository~T~ {
      <<interface>>
      +GetAsync(id)
      +Add(entity)
      +Remove(entity)
    }
    IRepository~T~ <|.. EfRepository~T~
```

```mermaid
classDiagram
    class IAracAsistani {
      <<interface>>
      +string Ad
      +Answer(context, history, question, ct)
    }
    IAracAsistani <|.. BulutAsistani
    BulutAsistani <|-- OpenAiUyumluAsistan
    IAracAsistani <|.. KayitOzetAsistani
    IAracAsistani <|.. YedekliAsistan
    YedekliAsistan o-- IAracAsistani : birincil + yedek
    class ListPage~T~ {
      <<abstract>>
      #LoadRows()
    }
    IPage <|.. ListPage~T~
    ListPage~T~ <|-- CrudPage~T~
    ListPage~T~ <|-- TablePage~T~
    CrudPage~T~ <|-- CustomersPage
    CrudPage~T~ <|-- VehiclesPage
    CrudPage~T~ <|-- PartsPage
```

Kalıtım EF Core'da tek tablo ve tür ayıracıyla saklanır. Parça satırı fiyatı katalogdan alınır; istemcinin gönderdiği parça fiyatına güvenilmez. Stok `private set` ile korunur. Veri erişimi generic `IRepository<T>` üzerinden yapılır. Masaüstünde liste ekranları soyut `ListPage<T>` sınıfından türetilir; ekle/düzenle/sil ekranları `CrudPage<T>`, salt okunur listeler `TablePage<T>` kullanır. Asistan katmanında Template Method (`BulutAsistani`) ve Decorator (`YedekliAsistan`) desenleri uygulanmıştır.

## API sözleşmesi

Tüm iş uçları `api/` altındadır ve oturum gerektirir. DTO'lar `OtoNabiz.Contracts` projesinde ortak kullanılır.

| Uç | İşlem |
|---|---|
| `POST auth/login`, `GET auth/me` | Giriş ve oturum bilgisi |
| `GET/POST customers`, `PUT/DELETE customers/{id}` | Müşteri kayıtları |
| `GET/POST vehicles`, `PUT/DELETE vehicles/{id}` | Araç kayıtları |
| `GET/POST parts`, `PUT/DELETE parts/{id}` | Parça kataloğu; yazma yöneticiye özel |
| `POST parts/{id}/receipts`, `POST parts/{id}/corrections` | Stok girişi / yönetici düzeltmesi |
| `GET parts/{id}/movements` | Hareket geçmişi |
| `GET/POST orders`, `GET/PUT orders/{id}` | Servis kaydı |
| `POST orders/{id}/lines`, `PUT/DELETE orders/{id}/lines/{lineId}` | Servis kalemleri |
| `POST orders/{id}/complete`, `POST orders/{id}/cancel` | Servis durumu |
| `PUT orders/{id}/payment` | Tam ödeme işareti |
| `GET/POST maintenance`, `PUT/DELETE maintenance/{id}` | Bakım planları |
| `GET dashboard`, `GET reports?from=...&to=...` | Özet / rapor |
| `POST vehicles/{id}/chat` | Araç geçmişi sohbeti |
| `GET/POST users`, `PUT users/{id}/state` | Yöneticiye özel hesap işlemleri |

Güncelleme ve durum isteklerinde `Version`, silmede `?version=` kullanılır. Stok girişi/düzeltmesinde `RequestId` tekrar gönderimde korunmalıdır. Sunucu ana verileri istemciden yeniden hesaplar. `400` geçersiz veri, `401` oturum, `403` yetki, `404` bulunamayan kayıt, `409` stok/sürüm çakışması, `429` kota, `503` bağlantı/AI kullanılabilirlik hatasıdır. Ayrıntı JSON `detail` alanında; model doğrulama hataları `errors` alanındadır.

## Güvenlik sınırları

- Girişte Identity parola hash'i ve başarısız deneme kilidi; uygulama oturumu dört saat.
- Bearer token sadece istemci belleğinde. Kullanıcı aktifliği ve güvenlik damgası her istekte doğrulanır.
- Genel istek sınırı, giriş için IP sınırı ve sohbet için kullanıcı sınırı.
- Tüm veri sorguları EF üzerinden; yalnız uygulama kilidi SQL'i sabit metindir.
- AI bağlamı seçili araçla sınırlı; modelin veritabanı yazma veya araç çağırma yetkisi yoktur.
- SQL/AI bağlantı sırları, TLS özel anahtarı ve gerçek müşteri verileri Git dışında tutulur.
