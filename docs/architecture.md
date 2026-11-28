# Mimari ve Teknik Tercihler

Finansal işlem ve para transferi sistemi: müşteri/hesap yönetimi, para yatırma–çekme–transfer, işlem geçmişi ve raporlama.
Kararların tek tek gerekçeleri ve elenen alternatifler: [decisions.md](decisions.md). Endpoint detayları: [api.md](api.md).

## 1. Genel bakış

```mermaid
flowchart LR
    U[Tarayıcı] -->|HTTP :3000| W[web<br/>nginx + React SPA]
    W -->|/api/* proxy| A[api<br/>ASP.NET Core 8]
    A -->|EF Core + Npgsql| D[(db<br/>PostgreSQL 16)]
```

| Bileşen | Teknoloji |
|---|---|
| API | .NET 8, ASP.NET Core (controller), EF Core 8 + Npgsql, FluentValidation, Serilog, JWT |
| Veritabanı | PostgreSQL 16 |
| Panel | React 19 + TypeScript + Vite, React Router; nginx ile sunulur |
| Test | xUnit, WebApplicationFactory, Testcontainers (gerçek PostgreSQL) |
| Çalıştırma | Docker Compose (db + api + web) |

## 2. Katmanlar

```mermaid
flowchart TB
    Api["Api<br/>Controller'lar, auth, hata yönetimi, DI (composition root)"]
    App["Application<br/>Servisler, DTO'lar, validator'lar, repository arayüzleri"]
    Dom["Domain<br/>Entity'ler ve iş kuralları (saf C#)"]
    Inf["Infrastructure<br/>EF Core, repository'ler, SQL, migration'lar"]
    Api --> App --> Dom
    Inf --> App
    Api -.->|sadece DI kaydı| Inf
```

- **Bağımlılık içe doğru akar (Dependency Inversion):** Domain hiçbir projeyi, Application EF Core'u bilmez. Repository arayüzleri Application'da, implementasyonları Infrastructure'da.
- **Zengin domain modeli:** Setter'lar `private`; bakiye sadece `Credit`/`Debit`, işlem durumu sadece `Complete`/`MarkFailed` ile değişir. Kurallar tek yerde ve unit test edilebilir.
- **Elenenler:** Tek proje (sorumluluk karışır), MediatR/CQRS (bu ölçek için gereksiz karmaşıklık), generic repository (DbSet'e bir şey katmaz).

```
src/
  FinansProje.Domain/          Customer, Account, FinancialTransaction, LedgerEntry, DomainException
  FinansProje.Application/     Customers/ Accounts/ Transactions/ Reports/ Common/
  FinansProje.Infrastructure/  Persistence/ (DbContext, Configurations, Repositories, Migrations, UnitOfWork)
  FinansProje.Api/             Controllers/ Auth/ ExceptionHandling/ Program.cs Dockerfile
tests/
  FinansProje.UnitTests/       domain + validator testleri (52)
  FinansProje.IntegrationTests/ API + gerçek PostgreSQL testleri (36)
frontend/                      React paneli (Dockerfile + nginx.conf)
docs/                          architecture.md, api.md, decisions.md
```

## 3. Veri modeli

```mermaid
erDiagram
    customers ||--o{ accounts : "sahip"
    accounts ||--o{ transactions : "kaynak (source)"
    accounts ||--o{ transactions : "hedef (target)"
    transactions ||--o{ ledger_entries : "kayıtlar"
    accounts ||--o{ ledger_entries : "hareketler"

    customers { bigint id PK; varchar national_id UK; varchar email UK; bool is_active }
    accounts { bigint id PK; bigint customer_id FK; varchar account_number UK; numeric balance "CHECK >= 0"; varchar status }
    transactions { bigint id PK; uuid transaction_no UK; varchar type; varchar status; numeric amount "CHECK > 0"; bigint source_account_id FK; bigint target_account_id FK; varchar idempotency_key UK; varchar failure_code; timestamptz created_at }
    ledger_entries { bigint id PK; bigint transaction_id FK; bigint account_id FK; varchar direction; numeric amount; numeric balance_after }
```

- **Para:** C# `decimal`, PostgreSQL `numeric(19,4)` — ikilik kayan nokta (`double`) yuvarlama hatası yok.
- **Silinmez geçmiş:** Müşteri/hesap silinmez, pasife alınır; tüm FK'ler `ON DELETE RESTRICT`. İşlem kaydı sadece `Pending → Completed | Failed` geçişi yapar; düzeltme gerekirse ters kayıt (yeni işlem) açılır.
- **Çift taraflı kayıt (ledger):** Her gerçekleşen hareket hesap başına bir `ledger_entries` satırı (Debit/Credit + `balance_after`). Ekstre ve mutabakat buradan; testlerde "ledger toplamı = bakiye" doğrulanır.
- **DB kısıtları (defense in depth):** `balance >= 0`, `amount > 0`, işlem türü–hesap tutarlılığı (Deposit sadece hedef, Withdrawal sadece kaynak, Transfer ikisi + farklı), `(status = 'Pending') = (completed_at IS NULL)`.
- **Anahtarlar:** İçeride `bigint identity` (küçük, sıralı indeks; kilit sırası için doğal sıra); dışarıya iş anahtarları açılır (`account_number`, `transaction_no`).

## 4. Para hareketi ve eşzamanlılık

```mermaid
sequenceDiagram
    participant C as İstemci
    participant S as TransactionService
    participant DB as PostgreSQL
    C->>S: POST /transfer + Idempotency-Key
    S->>DB: key daha önce kullanıldı mı?
    alt kullanıldı
        S-->>C: ilk sonuç (Idempotent-Replayed: true)
    else yeni
        S->>DB: BEGIN; SET LOCAL lock_timeout = '5s'
        S->>DB: SELECT … WHERE account_number = ANY(@n) ORDER BY id FOR UPDATE
        Note over S,DB: iki hesap ID sırasıyla kilitlendi
        S->>S: Complete() → bakiye + 2 ledger kaydı<br/>ya da MarkFailed(INSUFFICIENT_BALANCE…)
        S->>DB: INSERT işlem + ledger, UPDATE bakiyeler; COMMIT
        S-->>C: 201 (Completed) / 422 (Failed + transactionNo)
    end
```

| Risk | Önlem |
|---|---|
| **Lost update** (aynı hesaba eşzamanlı iki çekim) | `SELECT … FOR UPDATE`: ikinci işlem bekler, kilidi alınca güncel bakiyeyi okur (READ COMMITTED yeterli). Son savunma `CHECK (balance >= 0)`. |
| **Deadlock** (A→B ve B→A aynı anda) | Hesaplar tek sorguda `ORDER BY id` ile kilitlenir → herkes aynı sırayla kilitler, döngüsel bekleme oluşamaz. |
| **Asılı kalan istek** | `SET LOCAL lock_timeout = '5s'`; aşılırsa (ya da beklenmeyen deadlock olursa) 409 `CONCURRENCY_CONFLICT`. |
| **Çift işlem** (ağ hatası sonrası tekrar) | Zorunlu `Idempotency-Key`; aynı key → ilk sonuç, farklı içerik → 422. Eşzamanlı aynı key'i `idempotency_key` unique indeksi yakalar. |
| **Yarım işlem** (transferde hedef pasif) | Domain önce iki tarafı doğrular, sonra uygular; işlem tek DB transaction'ı (atomik). |

**Neden pessimistic?** Para hareketlerinde aynı hesap üzerinde çakışma olasılığı yüksek; optimistic yaklaşım yük altında sürekli retry demek. Transaction kısa (birkaç satır, dış çağrı yok) olduğu için kilit milisaniyeler tutulur. Çakışmanın nadir olduğu yerde (ör. müşteri bilgisi güncelleme) optimistic daha uygundur.

**Kanıt (integration testleri, gerçek PostgreSQL):** 1000 TL'den aynı anda 20 × 100 TL çekim → tam 10 başarılı, bakiye 0 · 40 çift yönlü paralel transfer → deadlock yok, toplam para korunur · aynı key ile 10 paralel istek → tek işlem.

## 5. Sorgu performansı ve indeksler

| İndeks | Hizmet ettiği sorgu |
|---|---|
| `transactions (source_account_id, created_at)` + `(target_account_id, created_at)` | Hesap geçmişi: `source = @id OR target = @id` → **BitmapOr** |
| `transactions (created_at)` | Tarih aralıklı raporlar |
| `transactions (transaction_no)` UNIQUE | İşlem detayı |
| `transactions (idempotency_key)` UNIQUE, partial | Çift işlem engeli |
| `accounts (account_number)` UNIQUE, `accounts (customer_id)` | Hesap arama / kilit sorgusu, müşterinin hesapları (Postgres FK'ye kendiliğinden indeks açmaz) |
| `ledger_entries (account_id, created_at)` | Hesap bazlı hareket raporu, ekstre |

**`EXPLAIN ANALYZE` — 500.000 işlem, 2.000 hesap (geçici bir veritabanında üretilen test verisi):**

| Sorgu | Plan | Süre |
|---|---|---|
| Hesap geçmişi, sayfa 1 (`ORDER BY created_at DESC, id DESC LIMIT 10`) | BitmapOr (iki bileşik indeks) → Bitmap Heap Scan (326 satır) → top-N heapsort | **2.2 ms** |
| Aynı sorgu, indeksler devre dışı | Parallel Seq Scan, 500.000 satır okundu | 28.5 ms (~13×, veriyle doğrusal büyür) |
| Hesap geçmişi toplam sayısı | BitmapOr → Aggregate | 0.8 ms |
| Kilit sorgusu (`… ORDER BY id FOR UPDATE`) | Index Scan (account_number) → Sort (id) → LockRows | 0.1 ms |
| Son 30 gün günlük rapor (`date_trunc … AT TIME ZONE`, `FILTER`) | Bitmap Index Scan (created_at, 41.185 satır) → GroupAggregate | 80 ms |

- **Okuma sorguları** `AsNoTracking` + doğrudan DTO projeksiyonu; liste satırları ledger'ı taşımaz, detay ayrı endpoint.
- **Raporlar** veritabanında tek geçişte koşullu toplamlarla (`SUM(...) FILTER (WHERE ...)`) hesaplanır; satırlar belleğe çekilmez. Dönem sınırları Türkiye saatine göre.
- **Sayfalama** offset (ödev sayfa numarası istiyor), `pageSize ≤ 100`, sıralama beyaz listeli ve `Id` ile deterministik. Çok büyük veride keyset sayfalama ve rapor için özet tablo / materialized view / okuma replikası önerilir.

## 6. Hata yönetimi

Tüm hatalar `GlobalExceptionHandler` (IExceptionHandler) ile **RFC 7807 ProblemDetails** + makine okunur `code` + `traceId`:

| Durum | HTTP | code örnekleri |
|---|---|---|
| Biçim/validasyon | 400 | `VALIDATION_ERROR` (alan bazında `errors`) |
| Kimlik / yetki | 401 / 403 | — |
| Bulunamadı | 404 | `NOT_FOUND` |
| Çakışma | 409 | `NATIONAL_ID_EXISTS`, `EMAIL_EXISTS`, `DUPLICATE_KEY`, `CONCURRENCY_CONFLICT` |
| İş kuralı | 422 | `INSUFFICIENT_BALANCE`, `ACCOUNT_NOT_ACTIVE`, `CUSTOMER_NOT_ACTIVE`, `IDEMPOTENCY_KEY_REUSED` |
| Çok fazla istek | 429 | `RATE_LIMITED` |
| Beklenmeyen | 500 | `INTERNAL_ERROR` (iç detay sızdırılmaz, loglanır) |

## 7. Güvenlik ve gözlemlenebilirlik

- **JWT Bearer**, varsayılan politika "giriş zorunlu" (secure by default). Roller: **Admin** (tümü), **Viewer** (sadece okuma; yazma → 403).
- Sabit süreli şifre karşılaştırma, genel hata mesajı, login'de IP başına rate limit (5/dk).
- Secret'lar repoda değil: lokalde user-secrets, Docker'da `.env` → ortam değişkeni. Eksik/zayıf ayarla uygulama başlamaz (fail fast).
- TCKN yanıtlarda maskeli, URL'de kullanılmaz, loglanmaz (KVKK). Güvenlik header'ları (nosniff, frame deny, referrer policy).
- **Serilog** yapılandırılmış log (istek logu + iş olayları), her hata yanıtında `traceId`, `/health` (DB kontrolü dahil).

## 8. Test

| Katman | Sayı | Ne doğrulanır |
|---|---|---|
| Unit | 52 | Domain kuralları, durum makinesi, çift taraflı kayıt, TCKN, validator'lar (sıralama beyaz listesi dahil) |
| Integration | 36 | Gerçek HTTP + auth + gerçek PostgreSQL (Testcontainers): CRUD, hata kodları, idempotency, **eşzamanlılık**, geçmiş filtreleri, raporlar |

## 9. Bilinçli kapsam dışı / geliştirme önerileri

- Tek para birimi (TRY); döviz ve kur çevrimi yok.
- Kullanıcılar ayardan (demo). Gerçek sistemde kullanıcı tablosu + Argon2/PBKDF2 (Identity) veya harici IdP (OIDC), refresh token, MFA.
- Senkron işleme; dış ödeme sistemiyle entegrasyonda `Pending` kalıcı olur, outbox + kuyruk ile asenkron işlenir.
- Çok büyük veri: keyset sayfalama, rapor için önceden toplanmış (pre-aggregated) tablolar, okuma replikası; ledger için tarih bazlı partitioning.
- Migration'lar şu an açılışta uygulanıyor (tek instance); çok instance'lı ortamda CI/CD adımı olarak çalıştırılmalı.
