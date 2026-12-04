import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // Send /api/... requests to the C# API, so the browser only talks to one address.
    proxy: {
      '/api': 'http://localhost:5251',
    },
  },
})
