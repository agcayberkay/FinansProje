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

## K12. Connection string
- **Seçilen:** Lokalde `dotnet user-secrets`, Docker'da `ConnectionStrings__Default` ortam değişkeni. Değer `appsettings.json` dosyasında yok.
- **Neden:** Şifre repoya girmiyor. Ayar bulunamazsa uygulama başlarken açık bir hata mesajıyla duruyor (fail fast).
