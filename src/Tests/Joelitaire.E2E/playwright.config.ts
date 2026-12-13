import { defineConfig, devices } from '@playwright/test'
import { defineBddConfig } from 'playwright-bdd'

const testDir = defineBddConfig({
  features: 'features/**/*.feature',
  steps: 'steps/**/*.ts',
})

export default defineConfig({
  testDir,
  timeout: 90_000,
  expect: { timeout: 10_000 },
  workers: 1,
  reporter: [['list'], ['html', { open: 'never' }]],
  projects: [
    { name: 'desktop', grepInvert: /@touch/, use: { ...devices['Desktop Chrome'] } },
    { name: 'touch-chromium', grep: /@touch/, use: { ...devices['Pixel 7'] } },
    { name: 'touch-webkit', grep: /@touch/, grepInvert: /@chromium-only/, use: { ...devices['iPhone 13'] } },
  ],
  use: {
    baseURL: 'https://localhost:5175',
    actionTimeout: 10_000,
    trace: 'retain-on-failure',
  },
})

