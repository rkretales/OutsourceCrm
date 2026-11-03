import { defineConfig } from 'vitest/config'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { tanstackRouter } from '@tanstack/router-plugin/vite'
import path from 'node:path'

// Under Aspire the API address arrives as service-discovery variables. Proxying /api keeps the
// browser on a single origin, so the session cookie is first-party and needs no CORS. The host is
// passed through so the API builds its SSO callback and redirects for this origin, not its own.
const apiTarget =
  process.env.services__api__http__0 ?? process.env.API_HTTP ?? 'http://localhost:5080'

export default defineConfig({
  plugins: [
    // Route code splitting only matters in the browser; under Vitest it just slows the first render.
    tanstackRouter({ target: 'react', autoCodeSplitting: !process.env.VITEST }),
    react(),
    tailwindcss(),
  ],
  resolve: { alias: { '@': path.resolve(import.meta.dirname, './src') } },
  server: {
    port: Number(process.env.PORT) || 5173,
    proxy: { '/api': { target: apiTarget, changeOrigin: false } },
  },
  test: {
    environment: 'jsdom',
    globals: true,
    setupFiles: ['./src/test/setup.ts'],
  },
})
