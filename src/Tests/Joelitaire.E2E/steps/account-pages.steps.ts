import { expect } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { drawButton, goHome, test } from './fixtures.js'

const { When, Then } = createBdd(test)

When('the player opens Profile from Home', async ({ page }) => {
  await goHome(page)
  await page.getByRole('button', { name: 'Account menu' }).click()
  await page.getByRole('menuitem', { name: 'Profile' }).click()
  await expect(page.getByRole('heading', { name: 'Profile', level: 1 })).toBeVisible()
})

When('the player chooses the Pelagic Atlas deck theme', async ({ page }) => {
  await page.getByRole('combobox', { name: 'Deck theme' }).selectOption({ label: 'Pelagic Atlas' })
  await expect.poll(() => page.getByRole('img', { name: /Pelagic Atlas deck concept/ })
    .evaluate(image => (image as HTMLImageElement).naturalWidth)).toBeGreaterThan(0)
})

When('the player returns Home', async ({ page }) => {
  await goHome(page)
})

Then('the stock displays the Pelagic Atlas card back', async ({ page }) => {
  await expect(drawButton(page)).toHaveCSS('background-image', /pelagic-atlas-back\.png/)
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
})
