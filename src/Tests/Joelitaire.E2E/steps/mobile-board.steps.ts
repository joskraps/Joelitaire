import { expect, type Page } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { drawButton, readBoard, test } from './fixtures.js'

const { When, Then } = createBdd(test)
const topWaste = (page: Page) => page.getByRole('group', { name: 'Waste cards' }).getByRole('button', { name: /, waste$/ })

When('the player taps the stock and selects the top waste card', async ({ page }) => {
  await drawButton(page).tap()
  await expect(page.getByText('Stock · 21', { exact: true })).toBeVisible()
  await topWaste(page).tap()
  await expect(topWaste(page)).toHaveAttribute('aria-pressed', 'true')
})

Then('tapping the selected card again clears selection', async ({ page }) => {
  await topWaste(page).tap()
  await expect(topWaste(page)).toHaveAttribute('aria-pressed', 'false')
})

Then('canceling a touch drag leaves the board unchanged', async ({ page }) => {
  const before = await readBoard(page)
  const card = topWaste(page)
  await card.scrollIntoViewIfNeeded()
  const bounds = await card.boundingBox()
  expect(bounds).not.toBeNull()
  const { x, y, width, height } = bounds!
  const start = { x: x + width / 2, y: y + Math.min(16, height / 2) }
  const end = { x: start.x, y: start.y + 20 }

  const session = await page.context().newCDPSession(page)
  try {
    await session.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [start] })
    await session.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [end] })
    await expect(page.locator('.drag-card-preview')).toBeVisible()
    await session.send('Input.dispatchTouchEvent', { type: 'touchCancel', touchPoints: [] })
  } finally {
    await session.detach()
  }
  await expect(page.locator('.drag-card-preview')).toHaveCount(0)
  expect(await readBoard(page)).toEqual(before)
})
