import { expect, type Page } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { drawButton, readBoard, test } from './fixtures.js'

const { When, Then } = createBdd(test)
const topWaste = (page: Page) => page.getByRole('group', { name: 'Waste cards' }).getByRole('button', { name: /, waste$/ })

Then('the whole board fits in narrow portrait', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 700 })
  const board = page.getByRole('group', { name: 'Klondike board' })
  await expect(board.getByRole('region', { name: /^Column / })).toHaveCount(7)
  const bounds = await board.getByRole('region', { name: 'Column 7', exact: true }).boundingBox()
  expect(bounds).not.toBeNull()
  expect(bounds!.x + bounds!.width).toBeLessThanOrEqual(320)
  const overflow = await page.locator('.app-content, .board-scroll, .board').evaluateAll(elements =>
    elements.some(element => element.scrollWidth > element.clientWidth),
  )
  expect(overflow).toBe(false)
})

When('the player taps the stock and selects the top waste card', async ({ page }) => {
  await drawButton(page).tap()
  await expect(drawButton(page)).toHaveAccessibleDescription('21 in stock')
  await topWaste(page).tap()
  await expect(topWaste(page)).toHaveAttribute('aria-pressed', 'true')
})

Then('tapping the selected card again clears selection', async ({ page }) => {
  await topWaste(page).tap()
  await expect(topWaste(page)).toHaveAttribute('aria-pressed', 'false')
})

Then('the player can use Help in portrait and landscape', async ({ page }) => {
  const before = await readBoard(page)
  const help = page.getByRole('button', { name: 'Help', exact: true })
  const dialog = page.getByRole('dialog', { name: 'How to play' })
  for (const viewport of [{ width: 320, height: 700 }, { width: 920, height: 400 }]) {
    await page.setViewportSize(viewport)
    await help.tap()
    await expect(dialog.getByText('Klondike rules')).toBeVisible()
    const bounds = await dialog.boundingBox()
    expect(bounds).not.toBeNull()
    expect(bounds!.y + bounds!.height).toBeLessThanOrEqual(viewport.height)
    await dialog.getByText('Complete all four foundations to win.', { exact: true }).scrollIntoViewIfNeeded()
    await expect(dialog.getByRole('button', { name: 'Close', exact: true })).toBeInViewport()
    await dialog.getByRole('button', { name: 'Close', exact: true }).tap()
    await expect(dialog).toBeHidden()
    await expect(help).toBeFocused()
  }
  expect(await readBoard(page)).toEqual(before)
})

Then('the landscape board fits beside the stock and accepts a draw', async ({ page }) => {
  const board = page.getByRole('group', { name: 'Klondike board' })
  await expect(board.getByRole('region', { name: /^Column / })).toHaveCount(7)
  let remaining = 24
  for (const viewport of [{ width: 568, height: 320 }, { width: 920, height: 400 }]) {
    await page.setViewportSize(viewport)
    const stock = (await drawButton(page).boundingBox())!
    const first = (await board.getByRole('region', { name: 'Column 1', exact: true }).boundingBox())!
    const last = (await board.getByRole('region', { name: 'Column 7', exact: true }).boundingBox())!
    expect(first.x).toBeGreaterThan(stock.x + stock.width)
    expect(first.y).toBeLessThan(stock.y + stock.height)
    expect(last.x + last.width).toBeGreaterThan(viewport.width - 30)
    expect(last.x + last.width).toBeLessThanOrEqual(viewport.width)
    expect(stock.width).toBeGreaterThanOrEqual(44)
    expect(stock.height).toBeGreaterThanOrEqual(44)
    await drawButton(page).tap()
    remaining -= 3
    await expect(drawButton(page)).toHaveAccessibleDescription(`${remaining} in stock`)
    const waste = (await topWaste(page).boundingBox())!
    expect(waste.width).toBeGreaterThanOrEqual(44)
    expect(waste.height).toBeGreaterThanOrEqual(44)
    expect(waste.x + waste.width).toBeLessThan(first.x)
    await expect(page.getByRole('group', { name: 'Waste cards' }).getByRole('img')).toHaveCount(2)
  }
})

Then('a long face-up column stays readable and scrolls vertically', async ({ page }) => {
  await page.setViewportSize({ width: 568, height: 320 })
  // Use a known midgame column for the layout check. Draws above use the real game.
  await page.route(/\/api\/solo\/[a-f\d-]+$/i, async route => {
    const response = await route.fetch()
    const game = await response.json()
    game.tableau[0] = Array.from({ length: 13 }, (_, index) => ({
      rank: 13 - index,
      suit: index % 2 ? 'hearts' : 'clubs',
    }))
    await route.fulfill({ response, json: game })
  })
  await page.reload()
  const column = page.getByRole('region', { name: 'Column 1', exact: true })
  await expect(column.getByRole('button')).toHaveCount(13)
  const rank = column.getByRole('button', { name: 'K of clubs, column 1' }).locator('.rank')
  const nextCard = column.getByRole('button', { name: 'Q of hearts, column 1' })
  const rankBounds = (await rank.boundingBox())!
  const nextBounds = (await nextCard.boundingBox())!
  expect(rankBounds.y + rankBounds.height).toBeLessThanOrEqual(nextBounds.y)
  const lastCard = column.getByRole('button', { name: 'A of clubs, column 1' })
  await lastCard.scrollIntoViewIfNeeded()
  await expect(lastCard).toBeInViewport({ ratio: .9 })
  const content = page.locator('.app-content')
  expect(await content.evaluate(element => element.scrollTop)).toBeGreaterThan(0)
  expect(await content.evaluate(element => element.scrollWidth <= element.clientWidth)).toBe(true)
})

When('the player starts a timed portrait deal from Home', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 500 })
  await page.getByRole('link', { name: /^(Play Solitaire|New game)$/ }).tap()
  await page.getByRole('checkbox', { name: 'Use a timer' }).check()
  await page.getByRole('button', { name: 'Deal cards' }).tap()
})

Then('the toolbar keeps the timer and Undo visible during play', async ({ page }) => {
  const controls = page.getByRole('group', { name: 'Game controls' })
  const timer = controls.getByRole('timer', { name: 'Time remaining' })
  const undo = controls.getByRole('button', { name: 'Undo' })
  await expect(timer).toHaveText('3:00')
  await expect(undo).toBeDisabled()
  await drawButton(page).tap()
  await expect(drawButton(page)).toHaveAccessibleDescription('23 in stock')
  await page.getByRole('region', { name: 'Column 7', exact: true }).scrollIntoViewIfNeeded()
  await expect(timer).toBeInViewport()
  await expect(undo).toBeInViewport()
  await undo.tap()
  await expect(drawButton(page)).toHaveAccessibleDescription('24 in stock')
})

Then('Concede is available from More actions', async ({ page }) => {
  await expect(page.getByRole('button', { name: 'Concede', exact: true })).toHaveCount(0)
  await page.getByRole('button', { name: 'More actions' }).tap()
  await page.getByRole('menuitem', { name: 'Concede', exact: true }).tap()
  const confirmation = page.getByRole('region', { name: 'Confirm concession' })
  await expect(confirmation.getByRole('button', { name: 'Confirm concession' })).toBeInViewport()
  await confirmation.getByRole('button', { name: 'Keep playing' }).tap()
  await expect(confirmation).toHaveCount(0)
  await expect(drawButton(page)).toBeEnabled()
})

Then('the compact landscape header shows the score, timer, and actions', async ({ page }) => {
  await page.setViewportSize({ width: 568, height: 320 })
  const heading = page.getByRole('heading', { name: 'Single Player · Draw one' })
  const header = page.locator('.game-page .table-header')
  await expect(header.getByText('Score: 0')).toBeVisible()
  await expect(header.getByRole('timer', { name: 'Time remaining' })).toBeVisible()
  await expect(header.getByRole('button', { name: 'Undo' })).toBeVisible()
  await expect(header.getByRole('button', { name: 'Help' })).toBeVisible()
  const titleBounds = (await heading.boundingBox())!
  const controlsBounds = (await header.getByRole('group', { name: 'Game controls' }).boundingBox())!
  expect(titleBounds.y).toBeLessThan(controlsBounds.y + controlsBounds.height)
  expect(titleBounds.y + titleBounds.height).toBeGreaterThan(controlsBounds.y)
  await header.getByRole('button', { name: 'More actions' }).tap()
  await expect(page.getByRole('menuitem', { name: 'Concede', exact: true })).toBeVisible()
  await page.keyboard.press('Escape')
})

Then('canceling a touch drag leaves the board unchanged', async ({ page }) => {
  const before = await readBoard(page)
  const card = topWaste(page)
  await card.scrollIntoViewIfNeeded()
  const bounds = await card.boundingBox()
  expect(bounds).not.toBeNull()
  const { x, y, width, height } = bounds!
  const start = { x: x + width / 2, y: y + Math.min(16, height / 2) }
  const end = { x: start.x + 20, y: start.y }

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
