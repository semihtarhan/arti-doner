# Artı Döner

Artı Döner için ASP.NET Core MVC tabanlı, Gel-Al sipariş akışına sahip web uygulaması.

## Teknoloji

- .NET 10 / ASP.NET Core MVC (Razor Views)
- PostgreSQL 17 + Entity Framework Core 10 (Npgsql)
- Cookie Authentication (esnaf paneli)
- Bootstrap 5, mobil öncelikli özel tema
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

### 2. Bağlantı dizesi (user-secrets)

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" `
  "Host=localhost;Port=5433;Database=arti_doner;Username=postgres;Password=<GUCLU_SIFRE>"
```

Bağlantı dizesi repoya yazılmaz; `dotnet user-secrets` deposunda tutulur.
Yayında aynı değer `ConnectionStrings__DefaultConnection` ortam değişkeniyle verilir.

### 3. Veritabanı ve çalıştırma

```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
dotnet ef database update
dotnet run
```

Uygulama açılışta bekleyen migration'ları uygular ve veritabanı boşsa başlangıç verisini ekler
(23 menü ürünü, 8 içerik, dükkan durumu). Mevcut veri asla ezilmez.

## Klasör Yapısı

```
Data/                  DonerDbContext, SeedData, DesignTimeDbContextFactory
Migrations/            EF Core migration'ları
Models/Entities/       ShopStatus, MenuItem, Ingredient, PickupOrder...
Models/Enums/          DonerStatus, CrowdStatus, OrderStatus, OrderType
Controllers/           Home (Faz 2'de Order, Verify, Admin eklenecek)
Views/                 Razor görünümleri
```

## Yol Haritası

- [x] Faz 1 — Entity'ler, DbContext, migration, seed
- [ ] Faz 2 — Ana sayfa, sepet, Gel-Al siparişi, e-posta doğrulama
- [ ] Faz 3 — Esnaf girişi, sipariş yönetimi, dükkan durumu, menü/içerik CRUD
- [ ] Faz 4 — Dockerfile, Render yayını, ortam değişkenleri
