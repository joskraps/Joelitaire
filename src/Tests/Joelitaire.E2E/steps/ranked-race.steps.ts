import { expect, type Page } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { drawButton, openHistory, readBoard, readTableau, test } from './fixtures.js'

const { When, Then } = createBdd(test)
const accept = (page: Page) => page.getByRole('button', { name: 'Accept match' })
const raceClock = (page: Page) => page.getByLabel('Race progress').getByText(/^Time remaining /)

When('both players join the ranked queue', async ({ page, race }) => {
  await page.getByRole('link', { name: 'Ranked Race ladder' }).click()
  await page.getByRole('button', { name: 'Join ranked queue' }).click()
  await expect(page.getByText('Waiting for an eligible opponent…')).toBeVisible()
  await race.guest.getByRole('link', { name: 'Ranked Race ladder' }).click()
  await race.guest.getByRole('button', { name: 'Join ranked queue' }).click()
  await expect(accept(page)).toBeEnabled()
  await expect(accept(race.guest)).toBeEnabled()
})

When('only the first player accepts the ready offer', async ({ page }) => {
  await accept(page).click()
})

Then('the first player waits and the second player can still accept', async ({ page, race }) => {
  await expect(page.getByText('Waiting for opponent to accept.')).toBeVisible()
  await expect(accept(page)).toBeDisabled()
  await expect(accept(race.guest)).toBeEnabled()
})

When('the second player accepts the ready offer', async ({ race }) => {
  await race.guest.route('**/api/race/ranked/*/match/presence', route => route.fulfill({ status: 204 }))
  await accept(race.guest).click()
})

Then('both players start the same ranked deal with a countdown', async ({ page, race }) => {
  for (const player of [page, race.guest]) {
    await expect(player.getByText('Waiting for both game screens to load…')).toBeVisible()
    await expect(drawButton(player)).toHaveCount(0)
  }
  await race.guest.unroute('**/api/race/ranked/*/match/presence')
  for (const player of [page, race.guest]) {
    await expect(drawButton(player)).toBeEnabled()
    await expect(player).toHaveURL(/#\/?ranked\/[a-f0-9-]{36}$/i)
    await expect(raceClock(player)).toHaveText(/^Time remaining (10:00|9:5\d)$/)
  }
  expect(new URL(page.url()).hash).toBe(new URL(race.guest.url()).hash)
  expect(await readTableau(page)).toEqual(await readTableau(race.guest))
  for (const player of [page, race.guest]) {
    await expect(raceClock(player)).not.toHaveText('Time remaining 10:00')
    await expect(drawButton(player)).toHaveAccessibleDescription('24 in stock')
  }
  for (const player of [page, race.guest]) {
    await drawButton(player).click()
    await expect(drawButton(player)).toHaveAccessibleDescription('23 in stock')
  }
  expect(await readBoard(page)).toEqual(await readBoard(race.guest))
})

Then('both see the draw and receive exactly one ladder point', async ({ page, race }) => {
  for (const player of [page, race.guest]) {
    await expect(player.getByText('Draw · points', { exact: true })).toBeVisible()
    await player.getByRole('link', { name: 'New race' }).click()
    await expect(player.getByText(/^Your rank \d+ · 1 points$/)).toBeVisible()
  }
})

Then("each player's Ranked Race history contains one draw", async ({ page, race }) => {
  for (const player of [page, race.guest]) {
    await openHistory(player, 'ranked-history')
    const history = player.getByRole('region', { name: 'Ranked Race history' })
    await expect(history.getByRole('row')).toHaveCount(2)
    await expect(history.getByRole('cell', { name: 'draw', exact: true })).toBeVisible()
    await expect(history.getByRole('cell', { name: '0', exact: true })).toBeVisible()
  }
})


When('the second player declines the ready offer', async ({ race }) => {
  await race.guest.getByRole('button', { name: 'Decline match' }).click()
})

Then('the second player has a cooldown and the first player can leave the queue', async ({ page, race }) => {
  await expect(race.guest.getByText(/Ready check cooldown. You can join again at/)).toBeVisible()
  await expect(race.guest.getByRole('button', { name: 'Join ranked queue' })).toHaveCount(0)
  await expect(page.getByText('Waiting for an eligible opponent…')).toBeVisible()
  await page.getByRole('button', { name: 'Leave queue' }).click()
  await expect(page.getByRole('button', { name: 'Join ranked queue' })).toBeVisible()
})
