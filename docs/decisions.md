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
