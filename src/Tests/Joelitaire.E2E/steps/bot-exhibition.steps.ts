import { expect } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { drawButton, goHome, readBoard, test } from './fixtures.js'

const { When, Then } = createBdd(test)

When('the player starts a verified Draw Three bot race with Quick difficulty and elapsed time', async ({ page }) => {
  await page.getByRole('link', { name: 'Bot Exhibition setup' }).click()
  await page.getByRole('combobox', { name: /^Draw/ }).selectOption('3')
  await page.getByLabel('Time mode').selectOption({ label: 'Elapsed Time' })
  await page.getByLabel('Guaranteed Solvable').check()
  await page.getByRole('radio', { name: /^Quick · 2 seconds/ }).check()
  await page.getByRole('button', { name: 'Start race' }).click()
  await expect(drawButton(page)).toBeEnabled()
  await expect(page.getByLabel('Race progress').getByText('Elapsed time 0:00', { exact: true })).toBeVisible()
})

When('draws from stock in the bot race', async ({ page, savedBoard }) => {
  await expect(page.getByText('Connecting to live updates…')).toHaveCount(0)
  const board = page.getByRole('group', { name: 'Klondike board' })
  const before = await board.boundingBox()
  const gate = Promise.withResolvers<void>()
  await page.route('**/api/race/bot/*/actions', async route => {
    await gate.promise
    await route.continue()
  }, { times: 1 })
  try {
    await drawButton(page).click()
    await expect(page.getByText('Sending move…')).toBeVisible()
    expect(await board.boundingBox()).toEqual(before)
  } finally {
    gate.resolve()
  }
  await expect(drawButton(page)).toHaveAccessibleDescription('21 in stock')
  expect(await board.boundingBox()).toEqual(before)
  savedBoard.afterDraw = await readBoard(page)
  expect(savedBoard.afterDraw.waste).toHaveLength(3)
})

Then("the bot publishes progress while the player's draw remains unchanged", async ({ page, savedBoard }) => {
  const progress = page.getByLabel('Race progress')
  await expect(progress.getByText(/^Bot score -?[1-9]\d*$|^Bot conceded$/)).toBeVisible({ timeout: 35_000 })
  await expect(progress.getByText('Elapsed time 0:00', { exact: true })).toHaveCount(0)
  expect(await readBoard(page)).toEqual(savedBoard.afterDraw)
})

When('the player returns Home and resumes the bot race', async ({ page }) => {
  await goHome(page)
  await page.getByRole('link', { name: 'Bot Exhibition setup' }).click()
  await page.getByRole('link', { name: 'Resume bot race' }).click()
})

Then("the bot race restores the player's stock and waste cards", async ({ page, savedBoard }) => {
  await expect(drawButton(page)).toBeEnabled()
  expect(await readBoard(page)).toEqual(savedBoard.afterDraw)
})

