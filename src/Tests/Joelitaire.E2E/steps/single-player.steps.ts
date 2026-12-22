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
    await expect(stock).toHaveAccessibleDescription(`${count} in stock`)
    await expect(stock).toBeFocused()
  }
})

Then('three waste cards are visible', async ({ page, savedBoard }) => {
  await expect(wasteCards(page)).toHaveCount(3)
  for (const card of await wasteCards(page).all()) await expect(card).toBeVisible()
  await expect(drawButton(page)).toHaveAccessibleDescription('18 in stock')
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
  const score = (await page.locator('.game-score strong').innerText()).trim()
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
Then('Home presents readable mode cards and consistent actions at desktop and narrow widths', async ({ page }) => {
  await expect(page.getByRole('link', { name: 'New game' })).toBeVisible()
  for (const width of [1120, 320]) {
    await page.setViewportSize({ width, height: 800 })
    await expect(page.getByRole('heading', { name: 'Choose a game', level: 1 })).toBeVisible()
    await expect(page.getByRole('heading', { name: 'Solo', level: 2 })).toBeVisible()
    await expect(page.getByRole('heading', { name: 'Multiplayer', level: 2 })).toBeVisible()
    const card = page.locator('.mode-card').filter({ has: page.getByRole('heading', { name: 'Single Player', level: 4, exact: true }) })
    const sizes = await card.evaluate(element => ({
      title: parseFloat(getComputedStyle(element.querySelector('h4')!).fontSize),
      description: parseFloat(getComputedStyle(element.querySelector('p')!).fontSize),
      action: element.querySelector('[data-slot="button"]')!.getBoundingClientRect().height,
    }))
    const sectionSize = await page.getByRole('heading', { name: 'Solo', level: 2 }).evaluate(element => parseFloat(getComputedStyle(element).fontSize))
    expect(sectionSize).toBeGreaterThan(sizes.title)
    expect(sizes.title).toBeGreaterThan(sizes.description)
    expect(sizes.action).toBeGreaterThanOrEqual(44)
    expect(await page.locator('.app-content').evaluate(element => element.scrollWidth <= element.clientWidth + 1)).toBe(true)
    await page.getByRole('button', { name: 'Multiplayer games' }).click()
    await expect(page.getByRole('region', { name: 'Multiplayer' })).toBeFocused()
    await page.getByRole('button', { name: 'Solo games' }).click()
    await expect(page.getByRole('region', { name: 'Solo' })).toBeFocused()
  }
})

When('the player opens Single Player configuration from Home', async ({ page }) => {
  await page.getByRole('link', { name: 'New game' }).click()
  await expect(page.getByRole('heading', { name: 'Set up a deal', level: 2 })).toBeVisible()
})

Then('the configuration is centered and usable at desktop and narrow widths', async ({ page }) => {
  for (const width of [1120, 320]) {
    await page.setViewportSize({ width, height: 800 })
    await expect(page.getByRole('heading', { name: 'Single Player', level: 1 })).toBeVisible()
    const panel = await page.getByRole('region', { name: 'Set up a deal' }).boundingBox()
    expect(panel).not.toBeNull()
    expect(Math.abs(panel!.x + panel!.width / 2 - width / 2)).toBeLessThan(12)
    expect(panel!.width).toBeLessThanOrEqual(640)
    const deal = await page.getByRole('button', { name: 'Deal cards' }).boundingBox()
    expect(deal!.height).toBeGreaterThanOrEqual(44)
    expect(await page.locator('.page-heading-content').evaluate(element => getComputedStyle(element).textAlign)).toBe('center')
    expect(await page.locator('.app-content').evaluate(element => element.scrollWidth <= element.clientWidth + 1)).toBe(true)
  }
})

When('the player returns Home from configuration', async ({ page }) => {
  await page.getByRole('link', { name: /Back to Home/ }).click()
})

Then('the Home game choices are available again', async ({ page }) => {
  await expect(page.getByRole('heading', { name: 'Choose a game' })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Joelitaire home' })).toHaveAttribute('aria-current', 'page')
  await expect(page.getByRole('link', { name: 'New game' })).toBeVisible()
})
Then('Daily Solo standings align with the ranked run card at desktop and narrow widths', async ({ page }) => {
  await page.getByRole('link', { name: 'Daily Solo ladder' }).click()
  const standings = page.getByRole('region', { name: 'Daily standings' })
  const setup = page.getByRole('region', { name: 'Ranked run setup' })
  await expect(standings.getByRole('heading', { name: 'Daily standings' })).toBeVisible()
  for (const width of [1120, 320]) {
    await page.setViewportSize({ width, height: 800 })
    const bounds = (await standings.boundingBox())!
    const run = (await setup.boundingBox())!
    expect(Math.abs(bounds.x - run.x)).toBeLessThan(1)
    expect(Math.abs(bounds.width - run.width)).toBeLessThan(1)
    const previous = (await standings.getByRole('button', { name: 'Previous day' }).boundingBox())!
    const next = (await standings.getByRole('button', { name: 'Next day' }).boundingBox())!
    expect(Math.abs(previous.width - next.width)).toBeLessThan(1)
    expect(previous.height).toBeGreaterThanOrEqual(44)
    expect(Math.abs(previous.height - next.height)).toBeLessThan(1)
    expect(await page.locator('.app-content').evaluate(element => element.scrollWidth <= element.clientWidth + 1)).toBe(true)
  }
})
