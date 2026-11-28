# FinansProje Panel (React)

FinansProje API'sinin yönetim paneli: giriş, müşteri ve hesap yönetimi, para yatırma/çekme/transfer, filtreli işlem geçmişi ve grafikli raporlar.

**Teknoloji:** React 19 + TypeScript + Vite + React Router. Ek UI/grafik kütüphanesi yok (grafik SVG ile); stiller `src/index.css`.

## Çalıştırma

**Docker ile (önerilen):** repo kökünde `docker compose up -d --build` → http://localhost:3000 (nginx statik dosyaları sunar, `/api`'yi API container'ına iletir).

**Geliştirme:**

```bash
cp .env.example .env     # API_URL=https://localhost:7217 (Visual Studio "https" profili)
npm install
npm run dev              # http://localhost:5173
```

`.env` değişirse `npm run dev` yeniden başlatılmalı.

## Yapı

```
src/
  api/          client.ts (fetch + token + ProblemDetails → ApiError), endpoints.ts, types.ts
  auth/         AuthContext (oturum, rol, otomatik çıkış)
  components/   Layout, CustomerForm, MoneyOperationModal, TransactionHistory, TransactionDetailModal,
                FlowChart (SVG grafik), Toast, ui.tsx (Modal, Field, Pagination, …)
  pages/        Login, Customers, CustomerDetail, AccountDetail, Transactions, Reports
  utils/        format.ts (TRY, tarih, hesap no), labels.ts, useAsync.ts
```

## Tasarım kararları

- **Tek origin:** geliştirmede Vite proxy, Docker'da nginx `/api`'yi API'ye iletir → CORS gerekmez.
- **Oturum:** token `sessionStorage`'da; süre dolunca veya 401'de otomatik çıkış. Viewer rolünde yazma butonları gizli (asıl kontrol API'de).
- **Para:** tutarlar API'ye string gönderilir (JS `number` = double hassasiyet kaybı yok); gösterimde `Intl.NumberFormat`.
- **Idempotency:** para hareketi formu açılınca bir `Idempotency-Key` üretilir; ağ hatasında aynı key ile tekrar denenir (çift işlem olmaz).
- **Hata modeli:** ProblemDetails `errors` alanları ilgili form alanının altında gösterilir.
- **Grafik:** tek eksen, iki seri, lejant, hover ipucu ve tablo görünümü (erişilebilirlik).
