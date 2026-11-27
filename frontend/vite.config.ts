import { defineConfig, loadEnv } from 'vite'
import react from '@vitejs/plugin-react'

// Geliştirmede /api istekleri .NET API'ye yönlendirilir (proxy).
// Tarayıcı açısından istekler aynı origin'e gittiği için CORS ayarına gerek kalmaz.
export default defineConfig(({ mode }) => {
  // API adresi frontend/.env dosyasındaki API_URL'den okunur (bkz. .env.example).
  const env = loadEnv(mode, '.', '')
  const apiUrl = env.API_URL || 'https://localhost:7217'

  return {
    plugins: [react()],
    server: {
      port: 5173,
      proxy: {
        '/api': {
          target: apiUrl,
          changeOrigin: true,
          // Geliştirmede ASP.NET Core'un self-signed sertifikası kullanılır; proxy bunu kabul etsin.
          secure: false,
        },
      },
    },
  }
})
