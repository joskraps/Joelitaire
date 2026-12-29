import { expect } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { drawButton, openHistory, registerPlayer, test } from './fixtures.js'

const { When, Then } = createBdd(test)

When('two players join a shared-board competition', async ({ page, race }) => {
  await page.getByRole('link', { name: 'Open Shared-board competition' }).click()
  await page.getByRole('button', { name: 'Create private room' }).click()
  const code = await page.getByRole('region', { name: 'Private room' }).getByLabel('Invite code').inputValue()
  await registerPlayer(race.guest)
  await race.guest.getByRole('link', { name: 'Open Shared-board competition' }).click()
  await race.guest.getByLabel('Invite code').fill(code)
  await race.guest.getByRole('button', { name: 'Join private room' }).click()
  await page.getByRole('button', { name: 'Ready', exact: true }).click()
  await race.guest.getByRole('button', { name: 'Ready', exact: true }).click()
  await page.getByRole('button', { name: 'Start competition' }).click()
})

Then('both players see independent scores and alternating turns', async ({ page, race }) => {
  await expect(drawButton(page)).toBeEnabled()
  await expect(drawButton(race.guest)).toBeDisabled()
  for (const player of [page, race.guest]) {
    await expect(player.getByText('You 0 · Opponent 0')).toBeVisible()
  }
  await page.setViewportSize({ width: 320, height: 700 })
  expect(await page.locator('.app-content, .board-scroll, .board').evaluateAll(elements =>
    elements.some(element => element.scrollWidth > element.clientWidth))).toBe(false)
  await drawButton(page).click()
  await expect(drawButton(race.guest)).toBeEnabled()
  await expect(drawButton(page)).toBeDisabled()
  await expect(drawButton(race.guest)).toHaveAccessibleDescription('23 in stock')
})

When('both competitors pass consecutively', async ({ page, race }) => {
  await race.guest.getByRole('button', { name: 'Pass turn' }).click()
  await page.getByRole('button', { name: 'Pass turn' }).click()
  await expect(page.getByText('Draw.', { exact: true })).toBeVisible()
  await expect(race.guest.getByText('Draw.', { exact: true })).toBeVisible()
})

Then("the competition is a draw in both players' histories", async ({ page, race }) => {
  for (const player of [page, race.guest]) {
    await openHistory(player, 'competition-history')
    await expect(player.getByRole('cell', { name: 'Draw', exact: true })).toBeVisible()
    await expect(player.getByRole('cell', { name: 'passes', exact: true })).toBeVisible()
  }
})
