import { expect } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { concedeSolo, drawButton, goHome, openHistory, readBoard, registerPlayer, test, wasteCards } from './fixtures.js'

const { Given, When, Then } = createBdd(test)

Given('a player creates an account and signs in', async ({ page }) => {
  await registerPlayer(page)
})

When('the player starts a Draw Three deal from Home', async ({ page }) => {
  await page.getByRole('link', { name: 'New game' }).click()
  await page.getByRole('radio', { name: 'Draw three' }).check()
  await page.getByRole('button', { name: 'Deal cards' }).click()
  await expect(page.getByRole('heading', { name: 'Single Player · Draw three' })).toBeVisible()
})

When('the player draws twice using the keyboard with focus restored after each draw', async ({ page }) => {
  const stock = drawButton(page)
  await stock.focus()
  for (const count of [21, 18]) {
    await page.keyboard.press('Enter')
    await expect(page.getByText('Stock · ' + count, { exact: true })).toBeVisible()
    await expect(stock).toBeFocused()
  }
})

Then('three waste cards are visible', async ({ page, savedBoard }) => {
  await expect(wasteCards(page)).toHaveCount(3)
  for (const card of await wasteCards(page).all()) await expect(card).toBeVisible()
  await expect(page.getByText('Stock · 18', { exact: true })).toBeVisible()
  savedBoard.afterDraw = await readBoard(page)
})

When('the player reloads the game', async ({ page }) => {
  await expect(page).toHaveURL(/#\/?solo$/)
  await page.reload()
})

Then('the same waste cards and stock count are restored', async ({ page, savedBoard }) => {
  await expect(wasteCards(page)).toHaveCount(3)
  expect(await readBoard(page)).toEqual(savedBoard.afterDraw)
})

When('the player concedes the deal', async ({ page }) => {
  await concedeSolo(page)
})

Then('Game History shows their Draw Three loss and final score', async ({ page }) => {
  const score = (await page.locator('.solo-stats strong').innerText()).trim()
  expect(score).toBe('0')
  await openHistory(page)
  const result = page.getByRole('row').filter({ has: page.getByRole('cell', { name: 'Loss', exact: true }) })
  await expect(result.getByRole('cell', { name: 'Three', exact: true })).toBeVisible()
  await expect(result.getByRole('cell', { name: score, exact: true })).toBeVisible()
})

Then('the account menu opens their stats showing one Single Player loss', async ({ page }) => {
  await goHome(page)
  await expect(page.getByRole('heading', { name: 'Your stats' })).toHaveCount(0)
  await page.getByRole('button', { name: 'Account menu' }).click()
  await page.getByRole('menuitem', { name: 'Your stats' }).click()
  await expect(page.getByRole('heading', { name: 'Your stats', level: 1 })).toBeVisible()
  const stats = page.getByRole('article', { name: 'Single Player' })
  await expect(stats.getByText('Losses', { exact: true }).locator('..').getByRole('definition')).toHaveText('1')
})

