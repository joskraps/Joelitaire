import { expect } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { concedeSolo, drawButton, openHistory, readBoard, registerPlayer, test, wasteCards } from './fixtures.js'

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

When('the player draws from stock', async ({ page }) => {
  await drawButton(page).click()
})

Then('three waste cards are visible', async ({ page, savedBoard }) => {
  await expect(wasteCards(page)).toHaveCount(3)
  for (const card of await wasteCards(page).all()) await expect(card).toBeVisible()
  await expect(page.getByText('Stock · 21', { exact: true })).toBeVisible()
  savedBoard.afterDraw = await readBoard(page)
})

When('the player reloads the game', async ({ page }) => {
  await expect(page).toHaveURL(/#solo$/)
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

