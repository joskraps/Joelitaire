import { expect, type Page } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { drawButton, readBoard, readTableau, registerPlayer, test } from './fixtures.js'

const { Given, When, Then } = createBdd(test)
const lobby = (page: Page) => page.getByRole('link', { name: 'Open Player Exhibition' })

Given('two players create accounts and sign in separately', async ({ page, race }) => {
  await registerPlayer(page)
  await registerPlayer(race.guest)
})

When('the host creates a Player Exhibition room and the guest joins by invite code', async ({ page, race }) => {
  await lobby(page).click()
  await page.getByRole('button', { name: 'Create race room' }).click()
  const code = page.getByRole('region', { name: 'Race lobby' }).getByLabel('Invite code')
  await expect(code).toHaveValue(/^[a-f0-9-]{36}$/i)
  await lobby(race.guest).click()
  await race.guest.getByRole('textbox', { name: 'Invite code' }).fill(await code.inputValue())
  await race.guest.getByRole('button', { name: 'Join race room' }).click()
  for (const player of [page, race.guest]) {
    await expect(player.getByText('Two players connected to the room.')).toBeVisible()
  }
})

When('the host sets a countdown before both players mark themselves ready', async ({ page, race }) => {
  await page.getByLabel('Time mode').selectOption({ label: 'Countdown' })
  await page.getByRole('button', { name: 'Save settings' }).click()
  await expect(race.guest.getByText('Draw One · 10 minute countdown · Random')).toBeVisible()
  await page.getByRole('button', { name: 'Ready', exact: true }).click()
  await race.guest.getByRole('button', { name: 'Ready', exact: true }).click()
  await expect(drawButton(page)).toBeEnabled()
  await expect(drawButton(race.guest)).toBeEnabled()
})

Then('both players start with the same visible tableau', async ({ page, race }) => {
  expect(await readTableau(page)).toEqual(await readTableau(race.guest))
})

When('both players draw from stock', async ({ page, race }) => {
  for (const player of [page, race.guest]) {
    await drawButton(player).click()
    await expect(drawButton(player)).toHaveAccessibleDescription('23 in stock')
  }
})

Then('both players reveal the same first stock card', async ({ page, race }) => {
  const firstDraw = await readBoard(race.guest)
  expect(await readBoard(page)).toEqual(firstDraw)
  expect(firstDraw.waste).toEqual([expect.stringMatching(/, waste$/)])
})

Then('both players see a points draw', async ({ page, race }) => {
  for (const player of [page, race.guest]) {
    await expect(player.getByText('Draw · points', { exact: true })).toBeVisible()
  }
})

