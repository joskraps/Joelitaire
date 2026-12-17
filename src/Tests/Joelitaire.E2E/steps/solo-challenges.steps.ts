import { expect } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { test } from './fixtures.js'

const { When, Then } = createBdd(test)

When("the player opens today's Solo Challenge and starts it", async ({ page }) => {
  await page.getByRole('link', { name: 'Joelitaire home' }).click()
  await page.getByRole('link', { name: 'Today’s challenge' }).click()
  await page.getByRole('button', { name: 'Start challenge' }).click()
  await expect(page.getByRole('group', { name: 'Klondike board' })).toBeVisible()
})

Then('the challenge goal and game are restored after a reload', async ({ page }) => {
  const game = page.url()
  const heading = await page.getByRole('heading', { level: 1 }).textContent()
  await expect(page.getByText(/0 \/ (4|20|21|52)$/)).toBeVisible()
  await page.reload()
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(heading!)
  await page.getByRole('link', { name: 'Solo Challenges' }).click()
  await page.getByRole('link', { name: 'Resume challenge' }).click()
  await expect(page).toHaveURL(game)
})

Then('the challenge goal fits beside the controls in landscape', async ({ page }) => {
  await page.setViewportSize({ width: 568, height: 320 })
  await expect(page.getByText(/0 \/ (4|20|21|52)$/)).toBeVisible()
  await expect(page.getByRole('button', { name: 'Help' })).toBeVisible()
  expect(await page.locator('.table-header').evaluate(header => header.scrollWidth <= header.clientWidth)).toBe(true)
})
