# Artı Döner

Artı Döner için ASP.NET Core MVC tabanlı, Gel-Al sipariş akışına sahip web uygulaması.

## Teknoloji

- .NET 10 / ASP.NET Core MVC (Razor Views)
- PostgreSQL 17 + Entity Framework Core 10 (Npgsql)
- Cookie Authentication (esnaf paneli)
- Bootstrap 5, mobil öncelikli sıcak esnaf teması
- MailKit (SMTP) + geliştirme için konsol e-posta göndericisi
- Docker + Render (yayın)

## Yerel Kurulum

### 1. PostgreSQL (Docker)

Makinede çalışan yerel PostgreSQL 5432 portunu kullandığı için proje veritabanı **5433** portunda çalışır:

```powershell
# Şifreyi kendiniz belirleyin ve bu dosyaya yazmayın; aynı değeri user-secrets'a girin.
$dbPassword = "guclu-bir-sifre"

docker run --name arti-doner-db `
  -e POSTGRES_PASSWORD=$dbPassword `
  -e POSTGRES_DB=arti_doner `
  -p 5433:5432 -d postgres:17
```

> Bu depoda hiçbir şifre, API anahtarı veya bağlantı dizesi tutulmaz.
> Tüm gizli değerler `dotnet user-secrets` (yerel) veya ortam değişkeni (canlı) ile verilir.

Sonraki açılışlarda:

```powershell
docker start arti-doner-db
```

### 2. Gizli ayarlar (user-secrets)

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" `
  "Host=localhost;Port=5433;Database=arti_doner;Username=postgres;Password=guclu-bir-sifre"

dotnet user-secrets set "Verification:Pepper" "<en az 32 karakterlik rastgele değer>"

# Esnaf paneli girişi (kullanıcı adı + şifre)
dotnet user-secrets set "Admin:Username" "esnaf"
dotnet user-secrets set "Admin:Password" "<güçlü bir şifre>"
```

Esnaf paneli: http://localhost:5006/Admin — şifre düz metin olarak saklanmaz;
uygulama açılışta `PasswordHasher` ile hash'ler. İsterseniz doğrudan
`Admin:PasswordHash` (Base64 PasswordHasher çıktısı) da verebilirsiniz.

> Geriye dönük uyumluluk: eski kurulumlardaki `Admin:Email` değeri, `Admin:Username`
> boşsa giriş kimliği olarak kabul edilir. Yeni kurulumlarda `Admin:Username` kullanın.
> E-posta doğrulama kapalıyken (`Verification:Enabled=false`, varsayılan) `Verification:Pepper`
> ve SMTP ayarları zorunlu değildir.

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
| `ConnectionStrings__DefaultConnection` | PostgreSQL bağlantı dizesi (`postgres://` veya Npgsql biçimi) |
| `Verification__Enabled` | E-posta doğrulama aç/kapat (varsayılan: `false` — kapalı) |
| `Verification__Pepper` | Kod hash anahtarı (yalnızca doğrulama açıkken zorunlu, ≥32 karakter) |
| `Admin__Username` | Esnaf giriş kullanıcı adı (eski `Admin__Email` geriye dönük yedek) |
| `Admin__Password` | Esnaf şifresi (açılışta hash'lenir) veya `Admin__PasswordHash` |
| `Verification__ExpiryMinutes` | Kod geçerlilik süresi (varsayılan 10) |
| `Verification__MaxAttempts` | Maksimum yanlış deneme (varsayılan 5) |
| `Verification__ResendCooldownSeconds` | Yeniden gönderme beklemesi (varsayılan 60) |
| `Verification__MaxResendsPerHour` | Saatlik yeniden gönderme limiti (varsayılan 3) |
| `Shop__EnforceHours` | Çalışma saatleri dışında siparişi kapat (`true`/`false`) |
| `Retention__PersonalDataDays` | Kişisel verilerin anonimleştirilme süresi (varsayılan 30 gün) |
| `Smtp__Host` | SMTP sunucusu; yalnızca `Verification__Enabled=true` iken canlıda zorunlu |
| `Smtp__Port` | Varsayılan 587 |
| `Smtp__UseStartTls` | `true` / `false` |
| `Smtp__User`, `Smtp__Password` | SMTP kimlik bilgileri |
| `Smtp__FromAddress`, `Smtp__FromName` | Gönderici adresi ve adı |

Canlıda eksik `Admin__Username/Password` her zaman; `Verification__Pepper` ve `Smtp__Host`
ise yalnızca `Verification__Enabled=true` iken açılışı engeller. Eksikse uygulama
**bilinçli olarak açılmaz** ve log'da nedenini yazar.

## E-posta Doğrulama (Geçici Olarak Kapalı)

`Verification:Enabled` bayrağı ile yönetilir. `appsettings.json` içinde şu an `false`:

| Değer | Davranış |
|---|---|
| `false` (şu an) | Sipariş KVKK onayından sonra doğrudan `Received` (Alındı) olarak oluşturulur, esnaf paneline hemen düşer. Doğrulama kodu üretilmez, e-posta gönderilmez, SMTP/Pepper gerekmez. Müşteri onay ekranından sonra doğrudan başarı sayfasına gider. |
| `true` | Eski akış: sipariş `PendingVerification` olur, 6 haneli kod e-posta ile gönderilir, kod doğrulanınca `Received` olur. |

Tekrar açmak için (Render'da ortam değişkeni olarak):

```
Verification__Enabled=true
Verification__Pepper=<en az 32 karakterlik rastgele değer>
Smtp__Host=...
Smtp__User=...
Smtp__Password=...
Smtp__FromAddress=...
```

Veritabanı şemasına, `VerificationCodeService`'e, `OrderVerificationCodes` tablosuna ve
KVKK onay alanlarına dokunulmadı; bayrak yalnızca sipariş oluşturma ve yönlendirme adımını
değiştirir. Doğrulama kapalıyken bile `IsEmailVerified` yeni siparişlerde `true` yazılır
(panel/takip sorgularının "onaylanmış sipariş" kapısı olarak kullanılır).

## Saat Dilimi

Tüm tarih/saatler veritabanında **UTC** saklanır; ekranda gösterilirken ve iş kurallarında
(çalışma saatleri, "bugünkü ciro", masa doluluğu) **her zaman `Europe/Istanbul`** kullanılır:

- `Models/ShopHours.cs`: `ToLocal(utc)` → dükkan saati; `StartOfTodayUtc(utc)` → dükkan gününün
  başlangıcı (UTC); `CurrentYear`.
- Görünümlerde `ToLocalTime()` / `DateTime.Now` **kullanılmaz**; bunlar sunucunun kendi saat
  dilimine (`TZ`) bağlıdır. Render'da `TZ=Europe/Istanbul` ayarlamak artık gerekli değildir
  (istenirse zararsız kalır).
- Sunucuda tzdata yoksa `Europe/Istanbul` bulunamazsa sabit **UTC+3**'e (Türkiye yaz saati
  uygulamıyor) düşülür ve başlangıçta uyarı loglanır.

Yeni bir yerde tarih gösterirken veya "bugün" hesabı yaparken `ShopHours` yardımcılarını kullanın.

## Çalışma Saatleri ve Sipariş Kapanışı

| Ortam | Davranış | Ayar |
|---|---|---|
| Canlı | Saatler uygulanır | `Shop:EnforceHours` = `true` (`appsettings.json`) |
| Geliştirme | Saatler uygulanmaz (test kolaylığı) | `Shop:EnforceHours` = `false` (`appsettings.Development.json`) |

Döner "Tükendi" ise veya saat dışındaysa sipariş alımı kapatılır: ana sayfada neden yazan
uyarı görünür, "Sepete Ekle" pasifleşir ve checkout'a girilemez.

`Shop:EnforceHours` = `false` iken saat kuralı **hiç uygulanmaz**: siparişler her saatte
açıktır ve masa rezervasyonu da saat sınırı olmadan alınır. Bu ayar geliştirme/test
ortamında varsayılan olarak kapalıdır (`appsettings.Development.json`).

## Masa Rezervasyonu

Müşteri, sipariş verirken isteğe bağlı olarak "masada servis" seçebilir.
Kroki üzerinden boş bir masa seçer ve 1–4 kişi arasında kişi sayısı belirtir.

- Masalar: 11 masa (kroki: `wwwroot/images/kroki.svg`, koordinatlar `Models/DiningTables.cs`).
- Dolu masa: bugün doğrulanmış aktif siparişler **ve** doğrulama bekleyen taze siparişler.
  Masa, doğrulama süresince tutulur; terk edilen sepetler 15 dakika sonra masayı bırakır.
- Aynı masaya eşzamanlı iki sipariş, PostgreSQL advisory lock ile engellenir.
- Rezervasyon yalnızca çalışma saatlerinde ve kapanıştan 30 dakika öncesine kadar alınır
  (`Shop:EnforceHours` açıkken).
- Çalışma saatleri: Pazartesi–Cuma 11:00–21:00, Cumartesi–Pazar 11:00–20:00.

## KVKK ve Kişisel Veriler

- Metin: `Models/Kvkk/KvkkText.cs` (sürüm `2026-12-08-v1`). Metin değiştiğinde `Version`
  artırılmalıdır; onay kayıtları bu sürümle saklanır.
- Herkese açık sayfa: `/Home/Kvkk` (footer'da bağlantı var).
- **Zorunlu onay adımı:** Checkout, siparişi oluşturmaz. Bilgiler oturumda taslak olarak
  tutulur ve kullanıcı `/Order/Consent` sayfasına yönlendirilir. Metnin sonuna gelmeden
  onay kutusu etkinleşmez (istemci tarafı `IntersectionObserver` + kaydırma kontrolü),
  sunucu tarafında da `ReadToEnd` ve `Accepted` zorunludur. Onaylanmadan sipariş
  oluşturulmaz ve doğrulama e-postası gönderilmez.
- Onay kanıtı `PickupOrders` tablosunda saklanır: `KvkkAcceptedAt`, `KvkkVersion`,
  `KvkkIpHash` (IP'nin HMAC-SHA256 özeti; ham IP tutulmaz). Esnaf panelinde sipariş
  kartında "🛡️ KVKK onayı" rozeti olarak görünür.
- **Saklama süresi (N = 30):** `PersonalDataRetentionService` her 6 saatte bir çalışır.
  Doğrulanmış siparişlerde 30 gün sonra ad, e-posta ve sipariş notu anonimleştirilir;
  sipariş, içerik ve tutar istatistik amacıyla kalır. Süre `Retention:PersonalDataDays`
  ile değiştirilebilir. Anonimleştirilen siparişe `AnonymizedAt` yazılır, işlem tekrar
  edilmez.
- Doğrulanmamış siparişler zaten 2 saatte iptal, 24 saatte silinir.

## Sipariş Akışı

1. Müşteri menüden ürün seçer, içerikleri (patates, domates, turşu, ketçap, mayonez) ekler/çıkarır.
2. Sepet session'da tutulur; **fiyat her zaman sunucuda DB'den hesaplanır**, istemciden fiyat kabul edilmez.
3. Checkout'ta ad soyad, e-posta ve sipariş notu alınır. Sipariş henüz oluşturulmaz;
   bilgiler oturumda taslak olarak tutulur.
4. KVKK aydınlatma metni baştan sona okunup onaylanır. Onay kaydı (tarih, sürüm, IP özeti)
   siparişe yazılır.
5. **E-posta doğrulama kapalıyken (varsayılan):** sipariş doğrudan `Received` (Alındı) olarak
   oluşturulur, esnaf paneline hemen düşer ve müşteri başarı sayfasına yönlendirilir.
6. **E-posta doğrulama açıkken:** sipariş `PendingVerification` olarak oluşturulur, 6 haneli
   kod e-postayla gönderilir (veritabanında HMAC-SHA256 ile hash'lenmiş tutulur).
   - 10 dakika geçerlilik, 5 yanlış deneme, 60 sn yeniden gönderme beklemesi, saatte en fazla 3 yeniden gönderme.
   - Kod doğruysa sipariş `Received` olur ve ancak o zaman esnaf paneline düşer.
7. Müşteri sipariş kodunu ve e-postasını girerek durum takibi yapabilir.

### Geliştirme modunda e-posta

Yalnızca `Verification:Enabled=true` iken geçerlidir: `Smtp:Host` boşken e-posta konsola yazılır
ve doğrulama ekranında **"Geliştirme modu · test kodu"** kutusunda gösterilir.

## Güvenlik Özeti

- Tüm POST uçlarında `[ValidateAntiForgeryToken]`.
- Hız sınırları (IP başına): sipariş uçları 30/dk, kod doğrulama 12/dk, esnaf girişi 8/5dk.
- Esnaf şifresi düz metin saklanmaz (`PasswordHasher`); ayrı cookie şeması, HttpOnly, 8 saat.
- 6 haneli kodlar HMAC-SHA256 + gizli pepper ile hash'lenir; sabit zamanlı karşılaştırma.
- Doğrulanmamış siparişler panele düşmez; 2 saat sonra iptal, 24 saat sonra silinir.
- Güvenlik başlıkları: `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`,
  `Permissions-Policy` ve canlıda `Content-Security-Policy`.
- E-posta şablonlarında kullanıcı metinleri HTML olarak kaçırılır.
- Ters vekil (Render) arkasında `ForwardedHeaders` ile gerçek IP/şema kullanılır.
  Bu sayede hız sınırları kullanıcı bazında çalışır ve cookie'ler HTTPS'te `Secure` olur.

## Docker ile Çalıştırma

### Yerel

```powershell
docker build -t arti-doner .
docker run --rm -p 8080:8080 `
  -e PORT=8080 `
  -e ConnectionStrings__DefaultConnection="Host=host.docker.internal;Port=5433;Database=arti_doner;Username=postgres;Password=<sifre>" `
  -e Verification__Pepper="<en az 32 karakterlik rastgele deger>" `
  -e Admin__Username="esnaf" `
  -e Admin__Password="<guclu sifre>" `
  -e Smtp__Host="smtp.example.com" `
  -e Smtp__FromAddress="no-reply@example.com" `
  arti-doner
```

→ http://localhost:8080

> Konteyner içinden yerel veritabanına erişmek için `host.docker.internal`
> kullanılır. Linux makinelerde `--add-host=host.docker.internal:host-gateway`
> gerekir.

### Render'a Yayın

En hızlı yol **Blueprint** (`render.yaml`) ile:

1. Render panelinde **New → Blueprint** seçin, bu GitHub deposunu bağlayın.
2. Render `render.yaml` dosyasını okur; web servisi (`arti-doner`) ve PostgreSQL
   veritabanını (`arti-doner-db`) oluşturur.
3. `sync: false` işaretli değerleri panelden girin:
   - `Admin__Username`, `Admin__Password` (esnaf girişi)
   - E-posta doğrulamayı açacaksanız: `Smtp__Host`, `Smtp__User`, `Smtp__Password`, `Smtp__FromAddress`
     ve `Verification__Enabled=true`
4. `Verification__Pepper` Render tarafından rastgele üretilir.
5. İlk deploy'da migration'lar otomatik uygulanır, seed verisi eklenir.

Blueprint kullanmadan elle de kurulabilir:

| Ayar | Değer |
|---|---|
| Service type | Web Service |
| Runtime | Docker |
| Dockerfile path | `./Dockerfile` |
| Health check path | `/healthz` |
| Port | Render'ın `PORT` değişkeninden okunur (entrypoint) |

> Render, bağlantı dizesini `postgres://kullanici:sifre@host/veritabani`
> biçiminde verir. Uygulama bunu açılışta Npgsql biçimine çevirir
> (`Data/ConnectionStringNormalizer.cs`); elle dönüştürmeniz gerekmez.

### Migration ve Veri Stratejisi

- Uygulama açılışta `DbContext.Database.MigrateAsync()` çağırır; bekleyen migration'lar
  uygulanır, veritabanı boşsa seed çalışır. Mevcut veri ezilmez.
- **Tek instance** varsayımı vardır. Birden fazla web instance'ı aynı anda açılırsa
  migration kilidi nedeniyle başlangıç yavaşlar; otomatik ölçekleme kullanmayın.
- Yeni migration eklemek için: `dotnet ef migrations add <Ad>` → commit → deploy.
- Yedekleme: Render PostgreSQL panelinden snapshot alın.

### Oturum ve Data Protection

Oturumlar ve Data Protection anahtarları bellektedir. Her yeniden başlatmada esnaf
oturumu ve sepetler sıfırlanır (müşteri siparişi etkilenmez, çünkü siparişler
veritabanındadır). Çok instance veya kalıcı oturum gerekirse Redis + kalıcı
Data Protection anahtarları eklenmelidir.

## Canlıya Çıkış Kontrol Listesi

1. **Publish çıktısı kullanın:** `dotnet publish -c Release -o publish`
   ve `publish/arti-doner.dll` çalıştırın. `dotnet run --environment Production`
   publish edilmemiş derlemede statik dosyaları boş döndürebilir; bu durumda uygulama
   otomatik olarak klasik statik dosya sunumuna düşer ve uyarı loglar.
   (Docker imajı zaten publish çıktısıyla oluşturulur.)
2. **ASPNETCORE_ENVIRONMENT=Production** ayarlayın (Dockerfile varsayılanı).
3. Yukarıdaki ortam değişkenlerini tanımlayın.
4. **Sağlık kontrolü:** `GET /healthz` → `{"status":"ok"}` (DB bağlantısını da kontrol eder).
5. Migration'lar uygulama açılışında otomatik uygulanır. Aynı anda birden fazla örnek
   çalıştırmayın (tek instance).
6. Data Protection anahtarları diske yazılmaz; her yeniden başlatmada esnaf oturumları ve
   sepetler sıfırlanır. Kalıcı oturum gerekiyorsa anahtarları veritabanına taşıyın.
7. `Security__DisableCsp=true` yalnızca acil durum içindir; CSP'yi kapatmadan sorunu çözün.
8. `Smtp__FromAddress` gerçek alan adınıza ait olmalı; SMTP sağlayıcısı SPF/DKIM doğrulaması ister.
9. CSS/JS değişikliklerinden sonra imajı yeniden derleyin
   (statik dosya parmak izleri publish anında üretilir).
10. `APP_UID` root olmayan kullanıcıdır; dosya yazma gerektiren bir özellik eklerseniz
    çalışma klasörünün izinlerini kontrol edin.

## Klasör Yapısı

```
Data/                  DonerDbContext, SeedData, DesignTimeDbContextFactory,
                       ConnectionStringNormalizer
docker/                entrypoint.sh (PORT -> Kestrel)
Migrations/            EF Core migration'ları
Models/Entities/       ShopStatus, MenuItem, Ingredient, PickupOrder...
Models/Enums/          DonerStatus, CrowdStatus, OrderStatus, OrderType
Models/ViewModels/     Ana sayfa, sepet, checkout, doğrulama, takip, admin
Models/Cart/           Session sepet modeli
Models/                ShopHours, DiningTables, MenuCategories, ShopInfo
Options/               Verification, Smtp, Admin, Shop, Retention ayarları
Security/              AdminAuth, AdminAuthService (PasswordHasher)
Services/              CartService, OrderService, ShopStateService,
                       VerificationCodeService, EmailSender'lar, temizlik servisleri
Controllers/           Home, Order, Admin
Views/                 Home, Order, Admin, Shared
wwwroot/               css, js, images, sounds, lib
Dockerfile             Çok aşamalı üretim imajı
render.yaml            Render Blueprint (web + PostgreSQL)
```

## Yol Haritası

- [x] Faz 1 — Entity'ler, DbContext, migration, seed
- [x] Faz 2 — Ana sayfa, sepet, Gel-Al siparişi, e-posta doğrulama
- [x] Faz 3 — Esnaf girişi, sipariş yönetimi, dükkan durumu, menü/içerik CRUD
- [x] Faz 4 — Dockerfile, Render yayını, ortam değişkenleri
