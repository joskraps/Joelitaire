import { Agent } from 'node:https'
import { readFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { join } from 'node:path'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { defineConfig } from 'vitest/config'
import { publicSeo } from './public-seo.ts'

const resolve = { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } }

export default defineConfig(({ command, isPreview, mode }) => {
  const port = Number(process.env.JOELITAIRE_WEB_PORT ?? 5174)
  const plugins = [react(), tailwindcss(), publicSeo(process.env.JOELITAIRE_PUBLIC_ORIGIN ?? 'https://localhost:' + port)]
  // Builds and Vitest do not start the development listener.
  if (command !== 'serve' || isPreview || mode === 'test') {
    return {
      resolve,
      appType: 'mpa',
      plugins,
      build: {
        rolldownOptions: {
          input: ['index.html', 'how-to-play/index.html', 'play/index.html'].map(page => fileURLToPath(new URL(page, import.meta.url))),
        },
      },
      test: {
        environment: 'jsdom',
        coverage: {
          provider: 'v8',
          include: ['src/**/*.{ts,tsx}'],
          exclude: ['src/test/**', 'src/**/*.test.{ts,tsx}', 'src/**/*.fixture.{ts,tsx}', 'src/**/*.d.ts'],
          reporter: ['text', 'html', 'json-summary', 'json'],
          thresholds: { lines: 95 },
        },
      },
    }
  }

  const directory = process.env.LOCALAPPDATA
  const cert = process.env.JOELITAIRE_TLS_CERT ?? (directory && join(directory, 'Joelitaire', 'https', 'joelitaire.pem'))
  const key = process.env.JOELITAIRE_TLS_KEY ?? (directory && join(directory, 'Joelitaire', 'https', 'joelitaire-key.pem'))
  if (!cert || !key) {
    throw new Error('Configure the local HTTPS certificate with scripts/setup-local-https.ps1 before starting Vite.')
  }

  const certificate = readFileSync(cert)
  return {
    resolve,
    plugins,
    server: {
      host: 'localhost',
      port,
      strictPort: true,
      https: { cert: certificate, key: readFileSync(key) },
      proxy: {
        '/api': {
          target: process.env.API_PROXY_TARGET ?? 'https://localhost:5080',
          ws: true,
          // This proxy should trust only the local service certificate.
          agent: new Agent({ ca: certificate }),
        },
      },
    },
  }
})
