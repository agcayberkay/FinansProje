# FinansProje — Finansal İşlem ve Para Transferi Sistemi

Müşterilerin hesaplarında bakiye tuttuğu ve birbirine para transferi yaptığı, **eşzamanlı kullanıma dayanıklı** bir finansal işlem sistemi: REST API (.NET 8 + PostgreSQL) ve React yönetim paneli.

| | |
|---|---|
| **Backend** | .NET 8, ASP.NET Core, EF Core 8 (Npgsql), FluentValidation, Serilog, JWT |
| **Veritabanı** | PostgreSQL 16 |
| **Arayüz** | React 19 + TypeScript + Vite (nginx ile sunulur) |
| **Test** | xUnit · 52 unit + 36 integration (Testcontainers ile gerçek PostgreSQL) |
| **Çalıştırma** | Docker Compose — tek komut |

## Hızlı başlangıç (Docker)

Gereksinim: Docker Desktop.

```bash
cp .env.example .env          # Windows PowerShell: Copy-Item .env.example .env
docker compose up -d --build
```

| Adres | |
|---|---|
| http://localhost:3000 | **Yönetim paneli** |
| http://localhost:8080/swagger | API dokümanı (Swagger UI) |
| http://localhost:8080/health | Sağlık kontrolü |

**Demo kullanıcılar** (`.env` içinde değiştirilebilir):

| Kullanıcı | Şifre | Rol |
|---|---|---|
| `admin` | `Admin.12345` | Tüm işlemler |
| `viewer` | `Viewer.12345` | Sadece görüntüleme |

Veritabanı şeması API açılışında migration'larla otomatik kurulur. Kapatmak: `docker compose down` (veri korunur) · `docker compose down -v` (veri silinir).

> `.env` dosyasındaki `JWT_KEY` ve şifreleri gerçek ortamda mutlaka değiştirin. `.env` git'e gönderilmez.

## Özellikler

- **Müşteri ve hesap yönetimi:** oluşturma, güncelleme, sayfalı listeleme; müşteriye birden fazla hesap; aktif/pasif durumu (silme yok); bakiye sorgulama.
- **Finansal işlemler:** para yatırma, çekme, hesaplar arası transfer; benzersiz işlem numarası; `Pending → Completed | Failed` durumları; tutar ve bakiye kontrolleri.
- **İşlem geçmişi:** hesap bazlı; tarih aralığı, tür, durum, min/max tutar filtreleri; sayfalama ve sıralama; işlem detayı (çift taraflı muhasebe kayıtlarıyla).
- **Raporlama:** toplam giriş/çıkış, günlük/haftalık/aylık raporlar, hesap bazlı hareket raporu, başarılı/başarısız istatistikleri.
- **Panel:** giriş ekranı, müşteri/hesap ekranları, para hareketi formları, filtreli geçmiş, grafikli rapor ekranı, rol bazlı arayüz.

## Öne çıkan teknik kararlar

| Konu | Karar |
|---|---|
| Para tipi | `decimal` / `numeric(19,4)` — hassasiyet kaybı yok |
| Eşzamanlılık | `SELECT … FOR UPDATE`; transferde iki hesap **ID sırasıyla** kilitlenir → deadlock yok; `lock_timeout` 5 sn |
| Çift işlem | Zorunlu `Idempotency-Key` + DB'de unique indeks |
| Silinmez geçmiş | İşlemler append-only (sadece durum geçişi) + çift taraflı ledger; FK'ler `RESTRICT` |
| Veri bütünlüğü | Tek DB transaction'ı + domain'de "önce doğrula, sonra uygula" + DB CHECK kısıtları |
| Sorgular | Sorguya özel bileşik indeksler (geçmiş: BitmapOr), DTO projeksiyonu, raporlar SQL'de tek geçişte |
| Hata yönetimi | RFC 7807 ProblemDetails + `code` + `traceId` |
| Güvenlik | JWT, Admin/Viewer rolleri, varsayılan "giriş zorunlu", login rate limit, secret'lar repoda değil |

Detaylar: **[docs/architecture.md](docs/architecture.md)** (mimari, veri modeli, eşzamanlılık, `EXPLAIN ANALYZE` sonuçları) ·
**[docs/api.md](docs/api.md)** (endpoint'ler, hata kodları, örnekler) ·
**[docs/decisions.md](docs/decisions.md)** (kararlar ve elenen alternatifler).

## Yerel geliştirme (Docker'sız API)

Gereksinim: .NET 8 SDK (veya .NET 9 SDK — proje `net8.0` hedefler), Node.js 20+, Docker (sadece DB için).

```bash
# 1) Veritabanı
cp .env.example .env
docker compose up -d db

# 2) API ayarları (secret'lar repoda değil; user-secrets'a yazılır)
cd src/FinansProje.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=finansdb;Username=finans_user;Password=<.env'deki şifre>"
dotnet user-secrets set "Auth:Jwt:Key" "<en az 32 karakterlik rastgele anahtar>"
dotnet user-secrets set "Auth:Users:0:Username" "admin"
dotnet user-secrets set "Auth:Users:0:Password" "Admin.12345"
dotnet user-secrets set "Auth:Users:0:Role" "Admin"
cd ../..

# 3) Şema ve API
dotnet tool restore
dotnet ef database update --project src/FinansProje.Infrastructure --startup-project src/FinansProje.Api
dotnet run --project src/FinansProje.Api --launch-profile https      # https://localhost:7217/swagger

# 4) Panel (ayrı terminal)
cd frontend
cp .env.example .env          # API_URL=https://localhost:7217
npm install
npm run dev                   # http://localhost:5173
```

## Testler

```bash
dotnet test
```

- **Unit (52):** domain kuralları, durum makinesi, çift taraflı kayıt, TCKN algoritması, validator'lar.
- **Integration (36):** gerçek uygulama (`WebApplicationFactory`) + Docker'da geçici PostgreSQL (**Testcontainers**); CRUD, yetki, hata kodları, idempotency, geçmiş ve raporlar.
- **Eşzamanlılık:** 1000 TL'den aynı anda 20 × 100 TL çekim → tam 10 başarılı, bakiye 0 · 40 çift yönlü paralel transfer → deadlock yok, toplam para korunur · aynı key ile 10 paralel istek → tek işlem.

Integration testleri için Docker çalışıyor olmalıdır.

## Proje yapısı

```
src/
  FinansProje.Domain/           Entity'ler ve iş kuralları (bağımlılıksız)
  FinansProje.Application/      Servisler, DTO'lar, validator'lar, repository arayüzleri
  FinansProje.Infrastructure/   EF Core, repository'ler, SQL raporları, migration'lar
  FinansProje.Api/              Controller'lar, kimlik doğrulama, hata yönetimi, Dockerfile
tests/
  FinansProje.UnitTests/
  FinansProje.IntegrationTests/
frontend/                       React paneli (Dockerfile, nginx.conf)
docs/                           architecture.md · api.md · decisions.md
docker-compose.yml              db + api + web
```

## Kapsam notları

- Tek para birimi (TRY); kur çevrimi kapsam dışı.
- Kullanıcılar demo amaçlı ayardan gelir; gerçek sistemde kullanıcı tablosu + güçlü şifre hash'i (Identity) veya harici kimlik sağlayıcı önerilir.
- İşlemler senkron işlenir; dış ödeme sistemi entegrasyonunda `Pending` kalıcı olur ve kuyrukla işlenir.
