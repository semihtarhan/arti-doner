# Artı Döner

Artı Döner için ASP.NET Core MVC tabanlı, Gel-Al sipariş akışına sahip web uygulaması.

## Teknoloji

- .NET 10 / ASP.NET Core MVC (Razor Views)
- PostgreSQL 17 + Entity Framework Core 10 (Npgsql)
- Cookie Authentication (esnaf paneli — Faz 3)
- Bootstrap 5, mobil öncelikli sıcak esnaf teması
- MailKit (SMTP) + geliştirme için konsol e-posta göndericisi
- Docker + Render (yayın)

## Yerel Kurulum

### 1. PostgreSQL (Docker)

Makinede çalışan yerel PostgreSQL 5432 portunu kullandığı için proje veritabanı **5433** portunda çalışır:

```powershell
docker run --name arti-doner-db `
  -e POSTGRES_PASSWORD=<GUCLU_SIFRE> `
  -e POSTGRES_DB=arti_doner `
  -p 5433:5432 -d postgres:17
```

Sonraki açılışlarda:

```powershell
docker start arti-doner-db
```

### 2. Gizli ayarlar (user-secrets)

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" `
  "Host=localhost;Port=5433;Database=arti_doner;Username=postgres;Password=<GUCLU_SIFRE>"

dotnet user-secrets set "Verification:Pepper" "<en az 32 karakterlik rastgele değer>"

# Esnaf paneli girişi
dotnet user-secrets set "Admin:Email" "esnaf@artidoner.local"
dotnet user-secrets set "Admin:Password" "<güçlü bir şifre>"
```

Esnaf paneli: http://localhost:5006/Admin — şifre düz metin olarak saklanmaz;
uygulama açılışta `PasswordHasher` ile hash'ler. İsterseniz doğrudan
`Admin:PasswordHash` (Base64 PasswordHasher çıktısı) da verebilirsiniz.

> `Verification:Pepper`, 6 haneli doğrulama kodlarının HMAC anahtarıdır. Repoya yazılmaz.
> Geliştirmede boş bırakılırsa geçici bir anahtar üretilir ve uygulama yeniden başlayınca
> eski kodlar geçersiz olur. Canlıda zorunludur.

### 3. Veritabanı ve çalıştırma

```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
dotnet ef database update
dotnet run
```

→ http://localhost:5006

Uygulama açılışta bekleyen migration'ları uygular ve veritabanı boşsa başlangıç verisini ekler
(23 menü ürünü, 5 içerik, dükkan durumu). Mevcut veri asla ezilmez.

## Ortam Değişkenleri (Canlı)

Render'da `:` yerine `__` kullanılır.

| Anahtar | Açıklama |
|---|---|
| `ConnectionStrings__DefaultConnection` | PostgreSQL bağlantı dizesi |
| `Verification__Pepper` | Kod hash anahtarı (zorunlu, ≥32 karakter) |
| `Admin__Email` | Esnaf giriş e-postası |
| `Admin__Password` | Esnaf şifresi (açılışta hash'lenir) veya `Admin__PasswordHash` |
| `Verification__ExpiryMinutes` | Kod geçerlilik süresi (varsayılan 10) |
| `Verification__MaxAttempts` | Maksimum yanlış deneme (varsayılan 5) |
| `Verification__ResendCooldownSeconds` | Yeniden gönderme beklemesi (varsayılan 60) |
| `Verification__MaxResendsPerHour` | Saatlik yeniden gönderme limiti (varsayılan 3) |
| `Smtp__Host` | SMTP sunucusu; boşsa sadece Development'ta konsola yazar |
| `Smtp__Port` | Varsayılan 587 |
| `Smtp__UseStartTls` | `true` / `false` |
| `Smtp__User`, `Smtp__Password` | SMTP kimlik bilgileri |
| `Smtp__FromAddress`, `Smtp__FromName` | Gönderici adresi ve adı |

## Masa Rezervasyonu

Müşteri, sipariş verirken isteğe bağlı olarak "masada servis" seçebilir.
Kroki üzerinden boş bir masa seçer ve kişi sayısını belirtir.

- Masalar: 11 masa (kroki: `wwwroot/images/kroki.svg`, koordinatlar `Models/DiningTables.cs`).
- Dolu masa: aynı gün içinde doğrulanmış ve `Alındı / Hazırlanıyor / Gel-Al'a Hazır`
  durumundaki siparişin masası; seçilemez.
- Rezervasyon yalnızca çalışma saatlerinde ve kapanıştan 30 dakika öncesine kadar alınır.
- Çalışma saatleri: Pazartesi–Cuma 11:00–21:00, Cumartesi–Pazar 11:00–20:00.
- Kurallar `Models/ShopHours.cs` içinde; sunucu tarafında tekrar doğrulanır.

## Çalışma Saatleri Dışında Sipariş

Döner tükendiyse **veya** çalışma saatleri dışındaysa sipariş alımı kapatılır:
ana sayfada uyarı görünür, "Sepete Ekle" düğmeleri devre dışı kalır ve checkout'a girilemez.

| Ortam | Davranış | Ayar |
|---|---|---|
| Canlı | Saatler uygulanır | `Shop:EnforceHours` = `true` (`appsettings.json`) |
| Geliştirme | Saatler **uygulanmaz** (test kolaylığı) | `Shop:EnforceHours` = `false` (`appsettings.Development.json`) |

Canlıda `Shop__EnforceHours` ortam değişkeniyle de yönetilebilir.

## Sipariş Akışı

1. Müşteri menüden ürün seçer, içerikleri (patates, domates, turşu, ketçap, mayonez) ekler/çıkarır.
2. Sepet session'da tutulur; **fiyat her zaman sunucuda DB'den hesaplanır**, istemciden fiyat kabul edilmez.
3. Checkout'ta ad soyad, e-posta ve sipariş notu alınır; sipariş `PendingVerification` olarak kaydedilir.
4. 6 haneli kod e-postayla gönderilir; veritabanında HMAC-SHA256 ile hash'lenmiş tutulur.
   - 10 dakika geçerlilik, 5 yanlış deneme, 60 sn yeniden gönderme beklemesi, saatte en fazla 3 yeniden gönderme.
5. Kod doğruysa sipariş `Received` olur ve ancak o zaman esnaf paneline düşer.
6. Müşteri sipariş kodunu ve e-postasını girerek durum takibi yapabilir.

### Geliştirme modunda e-posta

`Smtp:Host` boşken e-posta konsola yazılır ve doğrulama ekranında **"Geliştirme modu · test kodu"**
kutusunda gösterilir. Canlıda bu kutu görünmez; SMTP zorunludur.

## Klasör Yapısı

```
Data/                  DonerDbContext, SeedData, DesignTimeDbContextFactory
Migrations/            EF Core migration'ları
Models/Entities/       ShopStatus, MenuItem, Ingredient, PickupOrder...
Models/Enums/          DonerStatus, CrowdStatus, OrderStatus, OrderType
Models/ViewModels/     Ana sayfa, sepet, checkout, doğrulama, takip
Models/Cart/           Session sepet modeli
Options/               VerificationOptions, SmtpOptions
Services/              CartService, OrderService, VerificationCodeService,
                       EmailSender'lar, bekleyen sipariş temizliği
Security/              AdminAuth, AdminAuthService (PasswordHasher)
Controllers/           Home, Order, Admin
Views/                 Home, Order, Admin, Shared
```

## Yol Haritası

- [x] Faz 1 — Entity'ler, DbContext, migration, seed
- [x] Faz 2 — Ana sayfa, sepet, Gel-Al siparişi, e-posta doğrulama
- [x] Faz 3 — Esnaf girişi, sipariş yönetimi, dükkan durumu, menü/içerik CRUD
- [ ] Faz 4 — Dockerfile, Render yayını, ortam değişkenleri
