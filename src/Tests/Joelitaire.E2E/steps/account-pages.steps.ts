import { expect } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { drawButton, goHome, test } from './fixtures.js'

const { Given, When, Then } = createBdd(test)

Given('an anonymous visitor can load a deck preview', async ({ page }) => {
  const preview = await page.request.get('/deck-themes/pelagic-atlas-preview.jpg')
  expect(preview.ok()).toBe(true)
  expect(preview.headers()['content-type']).toContain('image/jpeg')
  const artwork = await page.request.get('/api/account/deck-themes/pelagic-atlas/back')
  expect(artwork.status()).toBe(401)
  const face = await page.request.get('/api/account/deck-themes/pelagic-atlas/faces')
  expect(face.status()).toBe(401)
})

When('the player opens Profile from Home', async ({ page }) => {
  await goHome(page)
  await page.getByRole('button', { name: 'Account menu' }).click()
  await page.getByRole('menuitem', { name: 'Profile' }).click()
  await expect(page.getByRole('heading', { name: 'Profile', level: 1 })).toBeVisible()
})

When('the player previews the Pelagic Atlas supporter deck', async ({ page }) => {
  await page.getByRole('button', { name: 'Deck theme Classic' }).press('Enter')
  const option = page.getByRole('menuitemradio', { name: /Pelagic Atlas.*Supporter pack/ })
  await expect(option.locator('img')).toHaveAttribute('src', '/deck-themes/pelagic-atlas-preview.jpg')
  await option.click()
  await expect.poll(() => page.getByRole('img', { name: /Pelagic Atlas deck concept/ })
    .evaluate(image => (image as HTMLImageElement).naturalWidth)).toBeGreaterThan(0)
  await expect(page.getByText('This deck requires the supporter pack. Classic is active.')).toBeVisible()
})

When('the player returns Home', async ({ page }) => {
  await goHome(page)
})

Then('the stock displays the Classic card back', async ({ page }) => {
  await expect(drawButton(page)).toHaveCSS('background-image', /repeating-linear-gradient/)
})

Then('account pages have readable cards and navigation at desktop and narrow widths', async ({ page }) => {
  const destinations = [
    { name: 'Profile', section: 'Account details' },
    { name: 'Friends', section: 'Find a player' },
    { name: 'Achievements', section: 'Badge collection' },
    { name: 'Your stats', section: 'Game results' },
    { name: 'Game history', section: 'Single Player' },
  ]
  const navigation = page.getByRole('navigation', { name: 'Account pages' })
  for (const width of [1120, 320]) {
    await page.setViewportSize({ width, height: 800 })
    for (const { name, section } of destinations) {
      await navigation.getByRole('link', { name, exact: true }).click()
      await expect(page.getByRole('heading', { name, level: 1, exact: true })).toBeVisible()
      await expect(navigation.getByRole('link', { name, exact: true })).toHaveAttribute('aria-current', 'page')
      await expect(page.getByRole('heading', { name: section, level: 2 })).toBeVisible()
      const navSizes = await navigation.getByRole('link').evaluateAll(links => links.map(link => link.getBoundingClientRect().height))
      expect(Math.min(...navSizes)).toBeGreaterThanOrEqual(44)
      expect(await page.locator('.app-content').evaluate(element => element.scrollWidth <= element.clientWidth + 1)).toBe(true)
    }
    await expect(page.getByRole('table', { name: 'Completed solo games' }).getByRole('cell', { name: 'Loss', exact: true })).toBeVisible()
    await expect(page.getByRole('combobox', { name: 'View' })).toBeVisible()
  }
  const view = page.getByRole('combobox', { name: 'View' })
  await view.selectOption('weekly-history')
  await expect(page).toHaveURL(/history\?view=weekly-history$/)
  await page.reload()
  await expect(view).toHaveValue('weekly-history')
  await page.goBack()
  await expect(view).toHaveValue('solo-history')
  await navigation.getByRole('link', { name: 'Profile', exact: true }).click()
  await page.getByRole('button', { name: 'Go to Appearance' }).click()
  await expect(page.getByRole('heading', { name: 'Appearance', exact: true })).toBeFocused()
})
