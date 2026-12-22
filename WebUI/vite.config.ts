import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { defineConfig } from 'vite'

// Geliştirmede API'ye proxy: CORS gerekmez, telefon aynı ağdan http://<pc-ip>:5173 ile bağlanabilir.
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    host: true,
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5219',
      '/notification-hub': { target: 'http://localhost:5219', ws: true },
    },
  },
})
