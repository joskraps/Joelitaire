import { expect } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { test } from './fixtures.js'

const { Given, Then } = createBdd(test)

Given('a visitor opens Joelitaire over HTTPS', async ({ page }) => {
  await page.goto('/')
  expect(new URL(page.url()).protocol).toBe('https:')
  expect(await page.evaluate(() => window.isSecureContext)).toBe(true)
})

Then('the app advertises a standalone launch with valid home-screen icons', async ({ page, request }) => {
  const link = await page.locator('link[rel="manifest"]').getAttribute('href')
  expect(link).toBeTruthy()
  const response = await request.get(link!)
  expect(response.ok()).toBe(true)
  expect(response.headers()['content-type']).toContain('application/manifest+json')
  const manifest = await response.json()
  expect(manifest).toMatchObject({ id: '/', name: 'Joelitaire', start_url: '/', scope: '/', display: 'standalone' })
  expect(manifest.icons.map((icon: { sizes: string }) => icon.sizes)).toEqual(['192x192', '512x512'])
  expect(manifest.icons[1].purpose).toContain('maskable')

  const appleIcon = await page.locator('link[rel="apple-touch-icon"]').getAttribute('href')
  expect(appleIcon).toBeTruthy()
  for (const [url, size] of [
    [manifest.icons[0].src, 192], [manifest.icons[1].src, 512], [appleIcon!, 180],
  ] as const) {
    const icon = await request.get(url)
    expect(icon.ok()).toBe(true)
    expect(icon.headers()['content-type']).toContain('image/png')
    const png = await icon.body()
    expect(png.subarray(12, 16).toString('ascii')).toBe('IHDR')
    expect([png.readUInt32BE(16), png.readUInt32BE(20)]).toEqual([size, size])
  }
})

Then('public support and privacy information is available before sign-in', async ({ page }) => {
  await page.getByRole('link', { name: 'Support', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Support', exact: true })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Forgot password' })).toBeVisible()
  await page.getByRole('navigation', { name: 'Account information' }).getByRole('link', { name: 'Privacy' }).click()
  await expect(page.getByRole('heading', { name: 'Privacy', exact: true })).toBeVisible()
  await expect(page.getByRole('heading', { name: 'Keeping and deleting information' })).toBeVisible()
})
