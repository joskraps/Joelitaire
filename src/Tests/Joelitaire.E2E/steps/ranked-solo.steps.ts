import { expect, type Page } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { concedeSolo, drawButton, openHistory, readBoard, readTableau, stockControl, test } from './fixtures.js'

const { When, Then } = createBdd(test)
const startRun = (page: Page) => page.getByRole('button', { name: 'Start ranked run' })
const weeklyAttempts = (page: Page, count: number) => page.getByText(new RegExp('^' + count + ' of 5 attempts remaining'))
const weeklyBest = (page: Page) => page.getByText(/^Your rank \d+ · Best score 0$/)

async function startRankedSolo(page: Page) {
  await startRun(page).click()
  await expect(drawButton(page)).toBeEnabled()
  await expect(page.getByRole('timer', { name: 'Time remaining' })).toHaveText(/^(10:00|9:5\d)$/)
}

Then('both Weekly Solo entrants get the same boards by attempt and the clock runs before any move', async ({ page, race }) => {
  let previous: string[] | undefined
  for (const attempt of [1, 2]) {
    for (const player of [page, race.guest]) {
      await player.getByRole('link', { name: 'Weekly Solo ladder' }).click()
      await expect(weeklyAttempts(player, 6 - attempt)).toBeVisible()
      await startRankedSolo(player)
    }
    const opening = await readTableau(page)
    expect(await readTableau(race.guest)).toEqual(opening)
    if (previous) expect(opening).not.toEqual(previous)
    previous = opening
    for (const player of [page, race.guest]) {
      await expect(player.getByRole('timer', { name: 'Time remaining' })).not.toHaveText('10:00')
      await expect(drawButton(player)).toHaveAccessibleDescription('24 in stock')
      await concedeSolo(player)
      await player.getByRole('link', { name: 'Joelitaire home' }).click()
    }
  }
})

async function finishWeekly(page: Page, score: number) {
  await expect(page.getByText('Score: ' + score, { exact: true })).toBeVisible()
  await concedeSolo(page)
  await page.getByRole('link', { name: 'Ranked standings' }).click()
}

When("both players start today's Daily Solo run", async ({ page, race }) => {
  for (const player of [page, race.guest]) {
    await player.getByRole('link', { name: 'Daily Solo ladder' }).click()
    await expect(player.getByText(/^3 of 3 attempts remaining/)).toBeVisible()
    await startRankedSolo(player)
  }
})

Then('both players see the same opening tableau and first stock card', async ({ page, race }) => {
  expect(await readTableau(page)).toEqual(await readTableau(race.guest))
  for (const player of [page, race.guest]) {
    await drawButton(player).click()
    await expect(drawButton(player)).toHaveAccessibleDescription('23 in stock')
    await expect(player.getByRole('timer', { name: 'Time remaining' })).not.toHaveText('10:00')
  }
  const firstDraw = await readBoard(page)
  expect(firstDraw.waste).toEqual([expect.stringMatching(/, waste$/)])
  expect(await readBoard(race.guest)).toEqual(firstDraw)
})

When('the first player concedes their Daily Solo run', async ({ page }) => {
  await concedeSolo(page)
  await page.getByRole('link', { name: 'Ranked standings' }).click()
})

Then('the first player can retry twice and practice after exhausting ranked attempts', async ({ page, race }) => {
  const opening = await readTableau(race.guest)
  for (const attempt of [2, 3]) {
    await expect(page.getByText(new RegExp(`^${4 - attempt} of 3 attempts remaining`))).toBeVisible()
    await startRankedSolo(page)
    await expect(page.getByText(new RegExp(`^Attempt ${attempt} of 3`))).toBeVisible()
    expect(await readTableau(page)).toEqual(opening)
    await concedeSolo(page)
    await page.getByRole('link', { name: 'Ranked standings' }).click()
  }
  await expect(page.getByText(/^0 of 3 attempts remaining/)).toBeVisible()
  await expect(startRun(page)).toBeDisabled()
  await expect(page.getByText(/^Your rank \d+ · Best score 0$/)).toBeVisible()
  await page.getByRole('button', { name: /Practice today/ }).click()
  await expect(page.getByText('Unranked practice')).toBeVisible()
  expect(await readTableau(page)).toEqual(opening)
  await concedeSolo(page)
  await openHistory(page, 'daily-history')
  const history = page.getByRole('table')
  await expect(history.getByRole('row')).toHaveCount(4)
  await expect(history.getByRole('cell', { name: 'Conceded', exact: true })).toHaveCount(3)
})

When('the player concedes a Weekly Solo attempt at zero points', async ({ page }) => {
  await page.getByRole('link', { name: 'Weekly Solo ladder' }).click()
  await expect(weeklyAttempts(page, 5)).toBeVisible()
  await startRankedSolo(page)
  await finishWeekly(page, 0)
  await expect(weeklyAttempts(page, 4)).toBeVisible()
})

When('concedes a second attempt after recycling the stock', async ({ page }) => {
  await startRankedSolo(page)
  for (let remaining = 23; remaining >= 0; remaining--) {
    await drawButton(page).click()
    await expect(stockControl(page)).toHaveAccessibleDescription(`${remaining} in stock`)
  }
  await page.getByRole('button', { name: 'Recycle waste' }).click()
  await finishWeekly(page, -20)
})

Then('the weekly ladder shows the higher score and three attempts remaining', async ({ page }) => {
  await expect(weeklyAttempts(page, 3)).toBeVisible()
  await expect(weeklyBest(page)).toBeVisible()
})

When('the player uses their last three weekly attempts', async ({ page }) => {
  for (let remaining = 2; remaining >= 0; remaining--) {
    await startRankedSolo(page)
    await finishWeekly(page, 0)
    await expect(weeklyAttempts(page, remaining)).toBeVisible()
  }
})

Then('the ladder keeps the best score and prevents another run', async ({ page }) => {
  await expect(startRun(page)).toBeDisabled()
  await expect(weeklyBest(page)).toBeVisible()
  await openHistory(page, 'weekly-history')
  await expect(page.getByRole('cell', { name: 'Conceded', exact: true })).toHaveCount(5)
  await expect(page.getByRole('cell', { name: '-20', exact: true })).toBeVisible()
})

