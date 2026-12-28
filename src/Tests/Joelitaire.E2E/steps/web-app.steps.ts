import { expect } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { drawButton, test } from './fixtures.js'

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

Then('the board stays readable in light and dark mode and remembers the chosen appearance', async ({ page }) => {
  const toggle = page.getByRole('switch', { name: 'Light mode' })
  const stock = drawButton(page)
  await expect(stock).toHaveAccessibleDescription('24 in stock')
  for (const light of [false, true]) {
    if (light) await toggle.press('Space')
    await expect(toggle).toHaveAttribute('aria-checked', String(light))
    await expect(stock).toHaveAccessibleDescription('24 in stock')
    const ratios = await page.getByRole('group', { name: 'Klondike board' }).evaluate(board => {
      const style = getComputedStyle(document.documentElement)
      const token = (name: string) => style.getPropertyValue(name).trim()
      const luminance = (color: string) => {
        const parts = [1, 3, 5].map(offset => Number.parseInt(color.slice(offset, offset + 2), 16) / 255)
        const [red, green, blue] = parts.map(value => value <= .04045 ? value / 12.92 : ((value + .055) / 1.055) ** 2.4)
        return .2126 * red + .7152 * green + .0722 * blue
      }
      const contrast = (first: string, second: string) => {
        const a = luminance(token(first))
        const b = luminance(token(second))
        return (Math.max(a, b) + .05) / (Math.min(a, b) + .05)
      }
      return {
        colorScheme: getComputedStyle(board).colorScheme,
        edges: contrast('--playing-card-edge', '--background'),
        slots: contrast('--pile-edge', '--background'),
        focus: contrast('--ring', '--background'),
        rank: contrast('--playing-card-ink', '--playing-card'),
        redSuit: contrast('--playing-card-red', '--playing-card'),
      }
    })
    expect(ratios.colorScheme).toBe(light ? 'light' : 'dark')
    for (const ratio of [ratios.edges, ratios.slots, ratios.focus]) expect(ratio).toBeGreaterThanOrEqual(3)
    for (const ratio of [ratios.rank, ratios.redSuit]) expect(ratio).toBeGreaterThanOrEqual(4.5)
  }
  await page.reload()
  await expect(toggle).toHaveAttribute('aria-checked', 'true')
  await expect(stock).toHaveAccessibleDescription('24 in stock')
})
