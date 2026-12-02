import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

const apiUrl = 'http://localhost:5080'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    // In development the browser only talks to Vite, which forwards API calls (D-016)
    proxy: {
      '/api': apiUrl,
      '/health': apiUrl,
    },
  },
  test: {
    environment: 'jsdom',
    setupFiles: './src/test/setup.ts',
  },
})
