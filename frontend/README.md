# FinansProje Panel (React)

Backend API'sini kullanan yönetim paneli: müşteri listeleme/oluşturma/güncelleme, aktif-pasif yönetimi, hesap açma ve hesap detayı.

**Teknoloji:** React 19 + TypeScript + Vite + React Router. Ek UI kütüphanesi yok; stiller `src/index.css` içinde.

## Çalıştırma

1. API adresini ayarlayın: `.env.example` dosyasını `.env` olarak kopyalayın. Varsayılan değer `API_URL=https://localhost:7217` (Visual Studio "https" profili).
2. API'yi başlatın (Visual Studio'da "https" profili veya):

```bash
dotnet run --project ../src/FinansProje.Api --launch-profile https
```

3. Paneli başlatın:

```bash
npm install
npm run dev
```

Panel: http://localhost:5173

> `.env` değiştirilirse `npm run dev` yeniden başlatılmalıdır (Vite ayarları başlangıçta okunur).

## Yapı

```
src/
  api/          client.ts (fetch + ProblemDetails hata modeli), endpoints.ts, types.ts
  components/   Layout, CustomerForm, Toast, ortak UI bileşenleri (ui.tsx)
  pages/        CustomersPage, CustomerDetailPage, AccountDetailPage
  utils/        format.ts (para/tarih/hesap no), useAsync.ts (yükleniyor/hata/veri)
```

## Tasarım kararları

- **Vite proxy:** `/api` istekleri geliştirmede API'ye yönlendirilir; tarayıcı aynı origin'e istek attığı için CORS ayarı gerekmez.
- **Hata modeli:** Backend'in ProblemDetails yanıtı `ApiError`'a çevrilir; alan hataları ilgili form alanının altında gösterilir.
- **Doğrulama:** Asıl doğrulama backend'dedir; formdaki kontroller sadece hızlı geri bildirim içindir.
