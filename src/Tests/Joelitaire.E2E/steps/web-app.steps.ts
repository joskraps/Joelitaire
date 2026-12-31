import { expect, type Locator } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { drawButton, test } from './fixtures.js'

const { Given, Then } = createBdd(test)

function contrast(first: string, second: string) {
  const luminance = (color: string) => {
    const channels = color.startsWith('#')
      ? [1, 3, 5].map(offset => Number.parseInt(color.slice(offset, offset + 2), 16))
      : color.match(/[\d.]+/g)!.slice(0, 3).map(Number)
    const [red, green, blue] = channels.map(channel => {
      const value = channel / 255
      return value <= .04045 ? value / 12.92 : ((value + .055) / 1.055) ** 2.4
    })
    return .2126 * red + .7152 * green + .0722 * blue
  }
  const a = luminance(first)
  const b = luminance(second)
  return (Math.max(a, b) + .05) / (Math.min(a, b) + .05)
}

async function expectFocusOutline(control: Locator, surface: 'inside' | '--background' | '--card') {
  await expect(control).toBeFocused()
  await expect(control).toHaveCSS('outline-style', 'solid')
  await expect(control).toHaveCSS('outline-width', '2px')
  const colors = await control.evaluate((element, surface) => {
    const style = getComputedStyle(element)
    return {
      outline: style.outlineColor,
      background: surface === 'inside' ? style.backgroundColor
        : getComputedStyle(document.documentElement).getPropertyValue(surface).trim(),
      foreground: style.color,
    }
  }, surface)
  expect(contrast(colors.outline, colors.background)).toBeGreaterThanOrEqual(3)
  if (surface === 'inside') expect(contrast(colors.foreground, colors.background)).toBeGreaterThanOrEqual(4.5)
}

Then('the home and profile controls have visible keyboard focus in both appearances', async ({ page }) => {
  const toggle = page.getByRole('switch', { name: 'Light mode' })
  const account = page.getByRole('button', { name: 'Account menu' })
  for (const light of [false, true]) {
    await page.mouse.move(0, 0)
    await page.getByRole('link', { name: 'Joelitaire home' }).press('Tab')
    await expectFocusOutline(toggle, '--card')
    if (light) await page.keyboard.press('Space')
    await expect(toggle).toHaveAttribute('aria-checked', String(light))
    await expectFocusOutline(toggle, '--card')
    await account.press('ArrowDown')
    const profile = page.getByRole('menuitem', { name: 'Profile' })
    await expectFocusOutline(profile, 'inside')
    await page.keyboard.press('ArrowDown')
    await expectFocusOutline(page.getByRole('menuitem', { name: 'Your stats' }), 'inside')
    await page.keyboard.press('ArrowUp')
    await expect(profile).toBeFocused()
    await page.keyboard.press('Enter')
    await expect(page.getByRole('heading', { name: 'Profile', level: 1 })).toBeVisible()
    const deck = page.getByRole('button', { name: 'Deck theme Classic' })
    await deck.press('Enter')
    const deckMenu = page.getByRole('menu', { name: 'Deck theme' })
    const focusedDeck = deckMenu.locator('[role="menuitemradio"]:focus')
    await expectFocusOutline(focusedDeck, 'inside')
    const firstDeck = await focusedDeck.innerText()
    await page.keyboard.press('ArrowDown')
    await expectFocusOutline(focusedDeck, 'inside')
    await expect(focusedDeck).not.toHaveText(firstDeck)
    await page.keyboard.press('Escape')
    await expectFocusOutline(deck, '--card')
    await page.getByRole('link', { name: 'Joelitaire home' }).click()
  }
})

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
  expect(manifest).toMatchObject({ id: '/', name: 'Joelitaire', start_url: '/play/', scope: '/', display: 'standalone' })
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
    await stock.press('Shift+Tab')
    await page.keyboard.press('Tab')
    await expectFocusOutline(stock, '--background')
    const { colorScheme, tokens } = await page.getByRole('group', { name: 'Klondike board' }).evaluate(board => {
      const style = getComputedStyle(document.documentElement)
      return { colorScheme: getComputedStyle(board).colorScheme, tokens: Object.fromEntries([
        'background', 'card', 'accent', 'accent-pressed', 'foreground', 'muted-foreground', 'input',
        'ring', 'warning', 'destructive', 'connection-good', 'selection', 'primary-foreground', 'primary',
        'primary-hover', 'primary-pressed', 'playing-card-edge', 'pile-edge', 'pile-ink', 'pile-surface',
        'playing-card-ink', 'playing-card-red', 'playing-card', 'playing-card-mark-dark', 'playing-card-mark-light',
      ].map(name => [name, style.getPropertyValue('--' + name).trim()])) }
    })
    expect(colorScheme).toBe(light ? 'light' : 'dark')
    const check = (first: string, second: string, minimum: number) => {
      expect(contrast(tokens[first], tokens[second]), `${colorScheme}: ${first} on ${second}`).toBeGreaterThanOrEqual(minimum)
    }
    for (const surface of ['background', 'card', 'accent', 'accent-pressed']) {
      for (const text of ['foreground', 'muted-foreground', 'warning', 'destructive', 'connection-good', 'selection']) {
        check(text, surface, 4.5)
      }
      for (const indicator of ['input', 'ring']) check(indicator, surface, 3)
    }
    for (const surface of ['primary', 'primary-hover', 'primary-pressed']) check('primary-foreground', surface, 4.5)
    for (const edge of ['playing-card-edge', 'pile-edge']) check(edge, 'background', 3)
    check('pile-edge', 'pile-surface', 3)
    check('pile-ink', 'pile-surface', 4.5)
    for (const suit of ['playing-card-ink', 'playing-card-red']) check(suit, 'playing-card', 4.5)
    check('playing-card-mark-dark', 'playing-card-mark-light', 3)
  }
  await page.reload()
  await expect(toggle).toHaveAttribute('aria-checked', 'true')
  await expect(stock).toHaveAccessibleDescription('24 in stock')
})

Then('light and dark illustrated card faces keep their contrast and selection outlines in both appearances', async ({ page }) => {
  // Exercise the illustrated face renderer with a test entitlement and no private artwork.
  await page.route('**/api/account/session', async route => {
    const response = await route.fetch()
    await route.fulfill({ response, json: { ...await response.json(), supporterPack: true } })
  })
  await page.route('**/api/account/deck-themes/**', route => route.fulfill({ status: 404 }))
  const toggle = page.getByRole('switch', { name: 'Light mode' })
  const card = page.getByRole('button', { name: /, column [1-7]$/ }).first()
  for (const theme of ['dust-meridian', 'signal-city']) {
    await page.evaluate(theme => {
      localStorage.setItem('joelitaire.deck-theme', theme)
      localStorage.setItem('joelitaire.color-scheme', 'dark')
    }, theme)
    await page.reload()
    await expect(card.locator('.illustrated-face')).toBeVisible()
    await card.press('Enter')
    await expect(card).toHaveAttribute('aria-pressed', 'true')
    const colors = () => card.evaluate(element => ({
      paper: getComputedStyle(element).backgroundColor,
      ink: getComputedStyle(element.querySelector('.face-index')!).color,
      outline: getComputedStyle(element).boxShadow,
    }))
    const dark = await colors()
    expect(contrast(dark.ink, dark.paper)).toBeGreaterThanOrEqual(4.5)
    expect(dark.outline.match(/inset/g)).toHaveLength(2)
    await toggle.press('Space')
    await expect(toggle).toHaveAttribute('aria-checked', 'true')
    await expect(card).toHaveAttribute('aria-pressed', 'true')
    expect(await colors()).toEqual(dark)
  }
})
