# Karar Günlüğü

Projede alınan teknik kararlar, gerekçeleri ve elenen alternatifler.

## K1. Katmanlı mimari
- **Seçilen:** Api → Application → Domain ← Infrastructure. Domain hiçbir projeye bağlı değil.
- **Neden:** Katmanlar ayrışıyor, bağımlılık yönü içe doğru (Dependency Inversion). Api, DI kayıtlarının yapıldığı composition root olduğu için Infrastructure'ı referans alıyor.
- **Elenen:** Tek proje (sorumluluklar karışıyor). Tam DDD + CQRS + MediatR (bu ölçek için gereksiz karmaşıklık).

## K2. Para tipi
- **Seçilen:** C# `decimal`, PostgreSQL `numeric(19,4)`.
- **Neden:** `double` ikilik tabanda tutulduğu için 0.1 gibi değerleri tam temsil edemez ve yuvarlama hataları birikir. `decimal` onluk tabanda kesin sonuç verir. Kullanıcıdan gelen tutar en fazla 2 ondalık basamak olabilir; DB'deki 4 basamak ara hesaplar için pay bırakır.

## K3. Primary key
- **Seçilen:** `bigint` identity.
- **Neden:** 8 byte'lık, sıralı ve hızlı bir indeks. Deadlock'u önlemek için kilitler ID sırasıyla alınacak, bigint bunun için doğal bir sıralama sağlıyor.
- **Elenen:** UUID v4 (rastgele değerler B-tree'de sayfa bölünmesine yol açıyor). UUID v7 (.NET 8'de ek paket gerektiriyor).
- **Not:** Dışarıya PK değil, iş anahtarları açılıyor (`AccountNumber`, `TransactionNo`).

## K4. Benzersiz işlem numarası
- **Seçilen:** Ayrı bir `TransactionNo` (uuid) kolonu. Uygulamada `Guid.NewGuid()` ile üretiliyor, üzerinde unique indeks var.
- **Neden:** Teknik anahtar (PK) ile iş anahtarı ayrışıyor. Numara tahmin edilemiyor ve üretmek için DB'ye ek istek gerekmiyor.
- **Elenen:** `TRX-20261127-000123` gibi okunabilir format (ek bir sequence ve formatlama mantığı gerektiriyor).

## K5. Silme politikası
- **Seçilen:** Müşteri ve hesap silinmiyor, pasife alınıyor. Foreign key'ler `ON DELETE RESTRICT`.
- **Neden:** Ödev silme istemiyor, işlem geçmişi korunmalı ve finansal kayıtlar yasal saklama yükümlülüğüne tabi.

## K6. Enum saklama
- **Seçilen:** `varchar` olarak string (`HasConversion<string>()`).
- **Neden:** DB'de okunabilir. Enum'a değer eklenince ya da sıralama değişince eski veri yanlış anlama gelmiyor.
- **Elenen:** `int` (okunmuyor ve sıralamaya bağımlı). PostgreSQL native enum (migration'larda zahmetli).

## K7. Zengin domain modeli
- **Seçilen:** Setter'lar `private`. Değişiklikler metotlarla yapılıyor (`Debit`, `Credit`, `Complete`, `MarkFailed`).
- **Neden:** İş kuralları tek yerde duruyor ve entity hiçbir zaman geçersiz bir duruma düşemiyor.
- **Detay:** Transferde önce iki hesap doğrulanıyor (`EnsureCanDebit`, `EnsureCanCredit`), sonra bakiyeler değiştiriliyor. Böylece işlem yarım kalamıyor.
- **Detay:** Domain'deki entity adı `FinancialTransaction`. Böylece veritabanı transaction'ı ile karışmıyor.

## K8. Kapsam
- Tek para birimi (TRY). Döviz çevrimi bilinçli olarak kapsam dışı bırakıldı.

## K9. EF Core konfigürasyonu
- **Seçilen:** Her entity için ayrı bir `IEntityTypeConfiguration` sınıfı, `ApplyConfigurationsFromAssembly` ile yükleniyor. Ortak kurallar (decimal hassasiyeti, enum'ların string olarak saklanması) `ConfigureConventions` içinde tek yerde tanımlı.
- **Neden:** DbContext küçük kalıyor ve her sınıfın tek bir sorumluluğu oluyor (SRP).
- **İsimlendirme:** `EFCore.NamingConventions` ile tablo ve kolon adları snake_case. Postgres'te elle SQL yazarken çift tırnak gerekmiyor.

## K10. İndeksler
| İndeks | Sorgu |
|---|---|
| `customers(national_id)` UNIQUE, `customers(email)` UNIQUE | Mükerrer kayıt engeli ve arama |
| `accounts(account_number)` UNIQUE | Hesap numarasıyla arama |
| `accounts(customer_id)` | Müşterinin hesapları. Postgres FK kolonlarına otomatik indeks açmaz |
| `transactions(transaction_no)` UNIQUE | İşlem detayı |
| `transactions(idempotency_key)` UNIQUE, partial | Çift işlemi DB seviyesinde engelliyor |
| `transactions(source_account_id, created_at)` ve `(target_account_id, created_at)` | Hesap geçmişi: `source = @id OR target = @id`. Postgres iki indeksi BitmapOr ile birleştirebilir |
| `transactions(created_at)` | Tarih aralıklı raporlar |
| `ledger_entries(account_id, created_at)`, `(transaction_id)` | Ekstre ve işlem detayı |

- İşlem geçmişi `ledger_entries` tablosundan değil `transactions` tablosundan okunuyor, çünkü başarısız işlemlerin ledger kaydı yok.
- Bileşik indeksler FK kolonuyla başladığı için EF ayrıca tek kolonlu FK indeksi açmıyor; gereksiz indeks oluşmuyor.

## K11. DB kısıtları (defense in depth)
- `balance >= 0`, `amount > 0`, `balance_after >= 0`.
- İşlem türü tutarlılığı: Deposit işleminde sadece hedef, Withdrawal'da sadece kaynak, Transfer'de ikisi de dolu ve birbirinden farklı.
- `(status = 'Pending') = (completed_at IS NULL)`.
- Tüm FK'ler `ON DELETE RESTRICT`. PK'ler `GENERATED ALWAYS AS IDENTITY`, yani elle id verilemiyor.

## K12. Connection string
- **Seçilen:** Lokalde `dotnet user-secrets`, Docker'da `ConnectionStrings__Default` ortam değişkeni. Değer `appsettings.json` dosyasında yok.
- **Neden:** Şifre repoya girmiyor. Ayar bulunamazsa uygulama başlarken açık bir hata mesajıyla duruyor (fail fast).

## K13. Application katmanı ve veri erişimi
- **Seçilen:** Özellik klasörleri (`Customers/`, `Accounts/`), her birinde servis arayüzü ve implementasyonu, DTO'lar (`record`) ve FluentValidation validator'ları. Her aggregate için özel bir repository (`ICustomerRepository`, `IAccountRepository`) ve `IUnitOfWork`. Arayüzler Application'da, implementasyonlar Infrastructure'da.
- **Neden:** Application, EF Core'u bilmiyor (Dependency Inversion). İleride gerekecek özel sorgular (`SELECT ... FOR UPDATE`) repository'nin doğal yeri. Unit testte sahte repository kullanılabiliyor.
- **Elenen:** MediatR/CQRS (bu ölçekte gereksiz). Generic `IRepository<T>` (DbSet'in üzerine bir şey katmıyor). Application'ın DbContext'e doğrudan bağımlı olması.
- Entity'ler API'den dönmüyor, DTO'ya çevriliyor. Böylece iç model ile API sözleşmesi birbirinden ayrışıyor ve over-posting riski kalmıyor.

## K14. Validasyon ve hata yanıtları
- Format kontrolleri FluentValidation ile yapılıyor: TCKN algoritması, e-posta, telefon, uzunluklar. İş kuralları Domain'de.
- `GlobalExceptionHandler` (IExceptionHandler) tüm hataları ProblemDetails (RFC 7807) formatında ve bir `code` alanıyla döndürüyor: validasyon 400, bulunamadı 404, çakışma 409, iş kuralı 422, diğer her şey 500 (iç detay sızdırılmadan, loglanarak).
- Mükerrer kayıt: önce "var mı?" kontrolüyle anlamlı bir mesaj veriliyor. Eşzamanlı isteklerde ise Postgres'in `23505` unique hatası `UnitOfWork` içinde `DuplicateKeyException`'a çevriliyor ve 409 dönüyor. Bu sayede Application, Npgsql'i bilmiyor.
- Durum isteği `bool? IsActive` alıyor. Alan gönderilmezse 400 dönülüyor; böylece kayıt yanlışlıkla pasife alınamıyor.

## K15. Diğer
- Hesap numarası: `RandomNumberGenerator` ile 16 haneli rastgele numara. Tahmin edilemiyor. Çakışma olursa en fazla 3 kez yeniden deneniyor.
- Hesap açma kuralı `Customer.OpenAccount` içinde: pasif müşteriye hesap açılamıyor.
- Sayfalama: `pageSize` en fazla 100 ile sınırlı ve sabit bir sıralama (`ORDER BY id`) kullanılıyor. Okuma sorguları `AsNoTracking`. DTO'ya projeksiyon, büyük veri setlerinin döndüğü geçmiş ve rapor sorgularında kullanılacak.
- TCKN kişisel veri (KVKK): yanıtlarda maskeleniyor (`100******46`) ve URL'lerde kullanılmıyor.
- Zaman: `TimeProvider` sayesinde testlerde sabit bir saat verilebiliyor.
- Enum'lar JSON'da da string (`JsonStringEnumConverter`).

## K16. Para hareketleri ve kilitleme
- **Akış:** Her işlem tek bir DB transaction'ı içinde çalışıyor (`IUnitOfWork.ExecuteInTransactionAsync`). Adımlar: `SET LOCAL lock_timeout = '5s'`, ardından `SELECT … FROM accounts WHERE account_number = ANY(@nums) ORDER BY id FOR UPDATE`, ardından `Complete()` ya da `MarkFailed()`, ardından `SaveChanges` ve `COMMIT`.
- **Deadlock önleme:** Transferde iki hesap tek sorguda, `ORDER BY id` ile kilitleniyor. A→B ve B→A transferleri aynı sırayla kilitlemeye çalıştığı için döngüsel bekleme oluşmuyor.
- **Isolation:** Postgres varsayılanı READ COMMITTED. `FOR UPDATE` ile kilidi alan işlem satırın en güncel hâlini okuyor.
- **Tek hesaplı işlemler de aynı yolu kullanıyor.** Atomik `UPDATE … WHERE balance >= x` alternatifi elendi: tek ve tutarlı bir kod yolu tercih edildi, ayrıca ledger'a `BalanceAfter` yazmak için bakiyenin okunması gerekiyor.
- **Pending:** Senkron işlemde Pending, transaction içindeki bellek durumu; DB'ye Completed ya da Failed olarak yazılıyor. Önce Pending kaydını commit'leyip sonra işlemek elendi: iki commit gerektiriyor ve askıda kalan kayıtlar için bir kurtarma işi lazım oluyor.
- **Failed kaydı:** İş kuralına takılan işlemler (yetersiz bakiye, pasif hesap) `Failed` olarak, `failure_code` ve sebeple kaydediliyor; bakiyeler değişmiyor ve 422 dönüyor. Biçim hataları (400) ve olmayan hesap (404) kayda geçmiyor.
- **Hata eşlemesi:** Deadlock (`40P01`) ve kilit zaman aşımı (`55P03`) 409 `CONCURRENCY_CONFLICT` olarak dönüyor. Hata durumunda ChangeTracker temizleniyor.

## K17. Idempotency
- `Idempotency-Key` header'ı zorunlu. Aynı key ile tekrar gelinirse ilk işlemin sonucu dönüyor ve `Idempotent-Replayed: true` header'ı ekleniyor. Aynı key farklı içerikle gelirse 422 `IDEMPOTENCY_KEY_REUSED`.
- Aynı anda aynı key ile gelen istekler unique indekse (`ix_transactions_idempotency_key`) takılıyor; ikinci istek kazananın sonucunu dönüyor.
- **Frontend:** Key form açıldığında üretiliyor. Ağ hatasında (sunucudan cevap gelmediğinde) aynı key korunuyor. Sunucu kesin bir cevap verdiyse yeni deneme yeni bir istek sayılıyor ve yeni key üretiliyor.

## K18. Tutar
- Validasyon: tutar > 0, en fazla 2 ondalık basamak, işlem başına en fazla 1.000.000 TL.
- API tutarı string olarak da kabul ediyor (`JsonNumberHandling.AllowReadingFromString`). Frontend tutarı string gönderiyor, böylece JS double'ından kaynaklanan hassasiyet kaybı oluşmuyor.

## K19. Doğrulanan eşzamanlılık senaryoları (elle, curl ile)
| Senaryo | Sonuç |
|---|---|
| 1000 TL bakiyeden aynı anda 20 × 100 TL çekim | 10 × 201, 10 × 422, bakiye 0, eksi bakiye yok |
| Aynı anda 20 × A→B ve 20 × B→A (10'ar TL) | 40 × 201, deadlock yok, bakiyeler korunuyor |
| Aynı key ile aynı anda 10 istek | Tek işlem açıldı |
| Ledger toplamı ile hesap bakiyesi | Eşleşiyor |

## K20. İşlem geçmişi
- **Endpoint'ler:** `GET /api/transactions` (tüm işlemler, `accountNumber` filtresi isteğe bağlı) ve `GET /api/accounts/{accountNumber}/transactions` (hesap bazlı kısa yol). İkisi aynı servis metodunu kullanıyor.
- **Filtreler:** `from` / `to` (offset'li ISO-8601, UTC'ye çevriliyor, iki uç da dahil), `type`, `status`, `minAmount` / `maxAmount`. Sayfalama `page` / `pageSize` (en fazla 100). Sıralama `sortBy` (createdAt | amount) ve `sortDirection` (asc | desc).
- **Güvenlik:** Sıralama alanı beyaz listeyle sınırlı (validator + enum); kullanıcı girdisi asla doğrudan `ORDER BY`'a gitmiyor.
- **Kararlı sayfalama:** Her sıralamaya ikinci anahtar olarak `Id` ekleniyor; aynı tarih ya da tutara sahip kayıtlar sayfalar arasında kaymıyor ya da tekrarlanmıyor.
- **Performans:** Sonuç doğrudan DTO'ya projeksiyonla alınıyor (`TransactionListItem`, ledger kayıtları olmadan). Hesap filtresi `(source_account_id, created_at)` ve `(target_account_id, created_at)` indekslerini kullanıyor (BitmapOr).
- **Bilinen bedel:** `COUNT(*)` büyük tablolarda maliyetli. Çok büyük veride keyset (cursor) sayfalama ve yaklaşık sayım bir alternatif; ödevin "sayfa numarası" beklentisi nedeniyle offset sayfalama seçildi.
- **Arayüz:** Hesap detayında filtreli geçmiş tablosu (hesaba göre +/− yön ve karşı hesap). "İşlemler" sayfasında tüm işlemler. Satıra tıklayınca ledger kayıtlarıyla birlikte detay penceresi açılıyor.

## K21. Raporlama
- **Endpoint'ler:** `GET /api/reports/summary` (toplam giriş/çıkış, net, transfer hacmi, tür sayıları, başarılı/başarısız, başarı oranı, hata koduna göre dağılım), `GET /api/reports/periodic?period=daily|weekly|monthly` ve `GET /api/reports/accounts` (en hareketli 50 hesap). `accountNumber` verilirse rapor o hesabın bakış açısıyla hesaplanıyor.
- **Hesaplama DB'de:** Ham SQL (`Database.SqlQuery<T>`) ve tek geçişte koşullu toplamlar (`SUM(...) FILTER (WHERE ...)`) kullanılıyor; satırlar belleğe çekilmiyor. Tüm değerler, dönem birimi dahil, SQL parametresi olarak gidiyor.
- **Giriş/çıkış tanımı:** Sistem genelinde giriş = yatırma, çıkış = çekme (transfer sistem içi bir hareket olduğu için ayrı "hacim" olarak raporlanıyor). Hesap bazında giriş = hesaba gelen, çıkış = hesaptan giden.
- **Saat dilimi:** Dönem sınırları `date_trunc(unit, created_at AT TIME ZONE 'Europe/Istanbul')` ile Türkiye saatine göre belirleniyor. Hafta pazartesi başlıyor (ISO). Hareket olmayan dönemler servis tarafında 0 ile dolduruluyor.
- **Hesap raporu ledger'dan:** Sadece gerçekleşen hareketler (Credit = giriş, Debit = çıkış). `GROUP BY a.id, c.id`: PK'ye göre gruplandığı için diğer kolonlar fonksiyonel olarak bağımlı.
- **Sınırlar:** Varsayılan aralıklar son 30 gün, 12 hafta ve 12 ay. En fazla 3 yıllık aralık; hesap raporu en fazla 50 satır (maliyet kontrolü).
- **Ölçek notu:** Çok büyük veride rapor sorguları OLTP tablosunu yorar. Bu durumda günlük özet tablosu (materialized view ya da gece çalışan bir iş) veya okuma replikası kullanılır.
- **Arayüz:** KPI kartları, kütüphanesiz SVG çubuk grafik (tek eksen, iki seri, lejant, hover ipucu, tablo görünümü), işlem dağılımı ve hata sebepleri, hesap bazlı tablo.

## K22. Kimlik doğrulama ve yetkilendirme
- **JWT Bearer:** `POST /api/auth/login` ile token alınıyor (HS256, 60 dakika, issuer/audience/lifetime doğrulanıyor, 30 sn clock skew).
- **Varsayılan kapalı:** Fallback policy her endpoint için oturum açmış kullanıcı istiyor. Açık olanlar `[AllowAnonymous]` ile işaretli (login, `/health`).
- **Roller:** Admin tüm işlemleri yapabiliyor. Viewer sadece okuyabiliyor. Yazma endpoint'leri (POST/PUT/PATCH) `[Authorize(Roles = "Admin")]`. Viewer ile yazma denemesi 403 dönüyor.
- **Kullanıcılar:** Demo kapsamında kullanıcılar ayardan geliyor (user-secrets ya da ortam değişkeni; repoda yok). Şifre karşılaştırması SHA-256 + `FixedTimeEquals` ile sabit sürede yapılıyor; kullanıcı yoksa da aynı işlem yapılıyor, cevap süresinden kullanıcının var olup olmadığı anlaşılamıyor. Hata mesajı genel ("kullanıcı adı veya şifre hatalı"). **Production'da:** kullanıcı tablosu + PBKDF2/Argon2 hash (ASP.NET Core Identity) ya da harici kimlik sağlayıcı (OIDC).
- **Fail fast:** JWT anahtarı 32 karakterden kısaysa ya da kullanıcı tanımlı değilse uygulama başlamıyor.
- **Rate limiting:** Girişte IP başına dakikada 5 deneme (fixed window). Aşılırsa 429 ProblemDetails + `Retry-After`.

## K23. Loglama, izlenebilirlik, sağlık
- **Serilog** ile yapılandırılmış loglama: ayarlar `appsettings` içindeki `Serilog` bölümünde. `UseSerilogRequestLogging` her isteği tek satırda logluyor (metot, yol, durum, süre, kullanıcı).
- **İş logları:** Tamamlanan işlemler Information, başarısızlar Warning seviyesinde; `TransactionNo`, tür, tutar ve hesaplar ayrı alanlar olarak yazılıyor. Kişisel veri (TCKN, ad) ve şifre loglanmıyor.
- **traceId:** Her ProblemDetails yanıtına `traceId` ekleniyor. Kullanıcının gördüğü hata ile sunucu logu bu değerle eşleştiriliyor.
- **Gövdesiz 401/403** yanıtları da `UseStatusCodePages` ile ProblemDetails formatına çevriliyor.
- **Health check:** `/health` (anonim, DB bağlantısını da kontrol ediyor). Docker ve orchestrator'lar için.
- **Güvenlik header'ları:** `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`.
- **Swagger:** XML yorumlar API dokümanına giriyor. Bearer şeması tanımlı, Authorize butonuyla denenebiliyor.

## K24. Panelde oturum
- Giriş ekranı var. Token `sessionStorage`'da tutuluyor (sekme kapanınca siliniyor). Süre dolunca ya da API 401 dönünce otomatik çıkış yapılıyor ve giriş ekranına yönlendiriliyor. Girişten sonra kullanıcı geldiği sayfaya dönüyor.
- Viewer rolünde yazma butonları gizleniyor. Asıl kontrol yine API'de (403); arayüz sadece kullanıcı deneyimi için.
- **Daha sıkı alternatif:** HttpOnly + Secure + SameSite cookie. JS token'ı hiç göremediği için XSS ile token çalınamaz; bedeli CSRF koruması gerektirmesi.

## K25. Test stratejisi
- **Unit (52 test):** domain kuralları (bakiye, durum makinesi, çift taraflı kayıt, "önce doğrula sonra uygula"), TCKN algoritması, validator'lar (tutar, sıralama beyaz listesi, tarih ve tutar aralığı), sayfalama, hesap no üretimi. DB yok, milisaniyeler içinde çalışıyor.
- **Integration (36 test):** `WebApplicationFactory<Program>` ile gerçek uygulama (auth, middleware, EF Core) ve **Testcontainers** ile gerçek PostgreSQL 16. In-memory provider elendi: satır kilitleri, CHECK kısıtları, unique indeksler ve ham SQL raporları orada gerçekten test edilemez.
- **Eşzamanlılık testleri:** 20 paralel çekim → tam 10 başarılı, bakiye 0. 40 çift yönlü paralel transfer → deadlock yok, toplam para korunuyor. Aynı key ile 10 paralel istek → tek işlem. Paralel karışık yük sonrası rapor neti = bakiye (mutabakat).
- **Kırılgan olmayan testler:** Her test kendi müşteri ve hesaplarını açıyor (algoritmaya uygun benzersiz TCKN üretiliyor), testler birbirinin verisine bağımlı değil. Tek container tüm test sınıflarınca paylaşılıyor (`ICollectionFixture`) ve hız korunuyor.
- **Kütüphane:** Sadece xUnit `Assert`. FluentAssertions v8'in lisansı ticari kullanımda ücretli olduğu için eklenmedi.

## K26. Docker ve dağıtım
- **Tek komut:** `docker compose up -d --build` ile db (postgres:16, healthcheck), api (.NET 8, multi-stage, root olmayan kullanıcı, 8080) ve web (node build → nginx, 80) ayağa kalkıyor.
- **Sıralama:** API, DB `service_healthy` olmadan başlamıyor. Migration'lar açılışta tekrar denemeli olarak uygulanıyor (`Database__MigrateOnStartup`).
- **Ayarlar:** `.env` dosyasından ortam değişkeni olarak geçiyor. `${JWT_KEY:?…}` ile eksik secret'ta compose başlamıyor (fail fast).
- **Ağ:** nginx tek origin sunuyor (SPA + `/api` proxy) → CORS yok. `try_files` ile derin linkler (ör. `/customers/3`) çalışıyor; hash'li asset'ler 1 yıl önbellekte; güvenlik header'ları var.
- **TLS:** Container içinde HTTP. TLS ters proxy ya da load balancer'da sonlanıyor (`Https__Redirect=false`).
- **Katman önbelleği:** Dockerfile'da önce `.csproj` / `package*.json` kopyalanıp restore ediliyor; kod değişse bile paket katmanı önbellekten geliyor.
- **`.gitattributes`:** Container'da çalışan dosyalar (`Dockerfile`, `*.conf`, `*.sh`) her zaman LF.
