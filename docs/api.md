# API Dokümanı

Etkileşimli doküman (Swagger UI): **http://localhost:8080/swagger** — endpoint açıklamaları koddaki XML yorumlarından üretilir.
Swagger'da önce `POST /api/auth/login` ile token alın, sağ üstteki **Authorize** butonuna token'ı yapıştırın.

## Genel kurallar

| Konu | Kural |
|---|---|
| Kimlik doğrulama | `Authorization: Bearer <accessToken>` — `/api/auth/login` ve `/health` hariç tüm uçlar giriş ister |
| Yetki | **Admin**: tümü. **Viewer**: sadece GET (yazma → 403) |
| Para hareketi | `Idempotency-Key` header'ı zorunlu (ör. UUID). Aynı key → ilk sonuç + `Idempotent-Replayed: true` |
| Tutar | `> 0`, en fazla 2 ondalık, işlem başına en fazla 1.000.000. Sayı veya string (`"1250.50"`) olarak gönderilebilir |
| Tarih | ISO-8601, offset'li (`2026-11-28T00:00:00+03:00`). Yanıtlarda UTC |
| Enum | Metin: `Deposit`, `Completed`, `Active` … |
| Sayfalama | `page` (1'den), `pageSize` (varsayılan 20, en fazla 100). Yanıt: `items, page, pageSize, totalCount, totalPages` |
| Hata | RFC 7807 ProblemDetails + `code` + `traceId` (aşağıda) |

## Uç noktalar

### Kimlik doğrulama
| Metot | Yol | Açıklama |
|---|---|---|
| POST | `/api/auth/login` | `{ username, password }` → `{ accessToken, expiresAt, username, role }`. IP başına 5 deneme/dk |
| GET | `/api/auth/me` | Token'daki kullanıcı ve rol |

### Müşteriler
| Metot | Yol | Rol | Açıklama |
|---|---|---|---|
| POST | `/api/customers` | Admin | `{ firstName, lastName, nationalId, email, phone? }` → 201 + `Location` |
| GET | `/api/customers?page&pageSize` | Okuma | Sayfalı liste |
| GET | `/api/customers/{id}` | Okuma | Detay (TCKN maskeli) |
| PUT | `/api/customers/{id}` | Admin | `{ firstName, lastName, email, phone? }` (TCKN değişmez) |
| PATCH | `/api/customers/{id}/status` | Admin | `{ isActive: true/false }` — silme yok, pasife alma |
| POST | `/api/customers/{id}/accounts` | Admin | Hesap aç (TRY, 16 haneli numara) → 201 |
| GET | `/api/customers/{id}/accounts` | Okuma | Müşterinin hesapları |

### Hesaplar
| Metot | Yol | Rol | Açıklama |
|---|---|---|---|
| GET | `/api/accounts/{accountNumber}` | Okuma | Detay ve güncel bakiye |
| PATCH | `/api/accounts/{accountNumber}/status` | Admin | `{ isActive }` — pasif hesapta para hareketi yapılamaz |
| GET | `/api/accounts/{accountNumber}/transactions` | Okuma | Hesap bazlı işlem geçmişi (filtreler aşağıda) |

### İşlemler
| Metot | Yol | Rol | Body |
|---|---|---|---|
| POST | `/api/transactions/deposit` | Admin | `{ accountNumber, amount, description? }` |
| POST | `/api/transactions/withdraw` | Admin | `{ accountNumber, amount, description? }` |
| POST | `/api/transactions/transfer` | Admin | `{ sourceAccountNumber, targetAccountNumber, amount, description? }` |
| GET | `/api/transactions` | Okuma | İşlem geçmişi (filtreler aşağıda) |
| GET | `/api/transactions/{transactionNo}` | Okuma | Detay + çift taraflı ledger kayıtları |

**Sonuç:** başarılı → **201** + işlem (status `Completed`). İş kuralına takılırsa (yetersiz bakiye, pasif hesap) işlem `Failed` olarak **kaydedilir** ve **422** döner; gövdede `code`, `transactionNo` ve `transaction` bulunur.

**Geçmiş filtreleri:** `accountNumber`, `from`, `to`, `type` (Deposit|Withdrawal|Transfer), `status` (Completed|Failed), `minAmount`, `maxAmount`, `page`, `pageSize`, `sortBy` (createdAt|amount), `sortDirection` (asc|desc).

### Raporlar
Ortak parametreler: `from`, `to` (verilmezse dönem türüne göre son 30 gün / 12 hafta / 12 ay), `accountNumber` (rapor o hesabın bakış açısıyla). Gün/hafta/ay sınırları Türkiye saatine göredir.

| Metot | Yol | İçerik |
|---|---|---|
| GET | `/api/reports/summary` | Toplam giriş/çıkış, net, transfer hacmi, tür sayıları, başarılı/başarısız, başarı oranı, hata koduna göre dağılım |
| GET | `/api/reports/periodic?period=daily\|weekly\|monthly` | Dönem başına giriş, çıkış, transfer hacmi, başarılı/başarısız (boş dönemler 0) |
| GET | `/api/reports/accounts` | En hareketli 50 hesap: giriş, çıkış, net, hareket sayısı, bakiye |

> Sistem genelinde **giriş = yatırılan, çıkış = çekilen** (transfer sistem içi olduğundan ayrı "hacim"). Hesap bazında giriş/çıkış transferleri de içerir.

### Sağlık
| GET | `/health` | Anonim; DB bağlantısı dahil `Healthy` |
|---|---|---|

## Örnek akış (curl)

```bash
# 1) Token
TOKEN=$(curl -s -X POST http://localhost:8080/api/auth/login -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"Admin.12345"}' | jq -r .accessToken)

# 2) Müşteri + hesap
curl -s -X POST http://localhost:8080/api/customers -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"firstName":"Ayşe","lastName":"Demir","nationalId":"10000000146","email":"ayse@ornek.com"}'
curl -s -X POST http://localhost:8080/api/customers/1/accounts -H "Authorization: Bearer $TOKEN"

# 3) Para yatırma (idempotent)
curl -s -X POST http://localhost:8080/api/transactions/deposit -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" -H "Idempotency-Key: $(uuidgen)" \
  -d '{"accountNumber":"<hesap-no>","amount":"1000.00","description":"İlk yatırma"}'

# 4) Geçmiş ve rapor
curl -s "http://localhost:8080/api/accounts/<hesap-no>/transactions?type=Deposit&sortBy=amount" -H "Authorization: Bearer $TOKEN"
curl -s "http://localhost:8080/api/reports/periodic?period=weekly" -H "Authorization: Bearer $TOKEN"
```

## Hata yanıtı

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "İşlem başarısız",
  "status": 422,
  "detail": "Hesap bakiyesi yetersiz.",
  "code": "INSUFFICIENT_BALANCE",
  "transactionNo": "8c763747-540f-4637-9688-9ff1896ce6e5",
  "traceId": "00-04acc021f305ed4112b4cc9969ec3969-c269520820c38b70-00"
}
```

| HTTP | code | Ne zaman |
|---|---|---|
| 400 | `VALIDATION_ERROR` | Biçim hatası; `errors` alanında alan bazında mesajlar |
| 401 | — | Token yok/geçersiz/süresi dolmuş; hatalı giriş |
| 403 | — | Viewer ile yazma denemesi |
| 404 | `NOT_FOUND` | Müşteri/hesap/işlem yok |
| 409 | `NATIONAL_ID_EXISTS`, `EMAIL_EXISTS`, `DUPLICATE_KEY` | Tekillik ihlali |
| 409 | `CONCURRENCY_CONFLICT` | Kilit 5 sn içinde alınamadı (tekrar deneyin) |
| 422 | `INSUFFICIENT_BALANCE`, `ACCOUNT_NOT_ACTIVE`, `CUSTOMER_NOT_ACTIVE` | İş kuralı |
| 422 | `IDEMPOTENCY_KEY_REUSED` | Aynı key farklı içerikle |
| 429 | `RATE_LIMITED` | Çok fazla giriş denemesi (`Retry-After`) |
| 500 | `INTERNAL_ERROR` | Beklenmeyen hata (detay loglarda, `traceId` ile) |
