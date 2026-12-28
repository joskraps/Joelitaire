import { expect } from '@playwright/test'
import { randomUUID } from 'node:crypto'
import { createBdd } from 'playwright-bdd'
import { drawButton, readBoard, test } from './fixtures.js'

const { When, Then } = createBdd(test)

When('the player creates a co-op room and invites a second player', async ({ page, race }) => {
  await page.getByRole('link', { name: 'Open Private co-op' }).click()
  await page.getByRole('button', { name: 'Create private room' }).click()
  const code = await page.getByRole('region', { name: 'Private room' }).getByLabel('Invite code').inputValue()
  await page.getByText('Share manually', { exact: true }).click()
  const invitation = await page.getByLabel('Invite link').inputValue()
  await race.guest.goto(invitation)
  await race.guest.getByRole('button', { name: 'Create account' }).click()
  await race.guest.getByLabel('Username').fill('e2e-' + randomUUID())
  await race.guest.getByLabel('Password').fill('E2e!' + randomUUID())
  await race.guest.getByRole('button', { name: 'Register', exact: true }).click()
  await expect(race.guest.getByRole('heading', { name: 'Join your friend' })).toBeVisible()
  await expect(race.guest.getByLabel('Invite code')).toHaveValue(code)
  await race.guest.getByRole('button', { name: 'Join private room' }).click()
})

Then('both players ready up and the host starts their shared board', async ({ page, race }) => {
  await expect(page.getByText('Both players connected')).toBeVisible()
  await page.getByRole('button', { name: 'Ready', exact: true }).click()
  await race.guest.getByRole('button', { name: 'Ready', exact: true }).click()
  await page.getByRole('button', { name: 'Start co-op' }).click()
  await expect(drawButton(page)).toBeEnabled()
  await expect(drawButton(race.guest)).toBeDisabled()
  await page.setViewportSize({ width: 320, height: 700 })
  const board = page.getByRole('group', { name: 'Klondike board' })
  await expect(board.getByRole('region', { name: /^Column / })).toHaveCount(7)
  const overflow = await page.locator('.app-content, .board-scroll, .board').evaluateAll(elements =>
    elements.some(element => element.scrollWidth > element.clientWidth))
  expect(overflow).toBe(false)
})

When('the host draws and the guest reloads the room', async ({ page, race }) => {
  await drawButton(page).click()
  await expect(drawButton(page)).toBeDisabled()
  await expect(drawButton(race.guest)).toBeEnabled()
  await race.guest.reload()
  await expect(drawButton(race.guest)).toBeEnabled()
})

Then('both players see the same waste card and the guest can pass', async ({ page, race }) => {
  await expect(drawButton(race.guest)).toHaveAccessibleDescription('23 in stock')
  expect(await readBoard(page)).toEqual(await readBoard(race.guest))
  await race.guest.getByRole('button', { name: 'Pass turn' }).click()
  await expect(drawButton(page)).toBeEnabled()
  await expect(drawButton(race.guest)).toBeDisabled()
})

When('both players agree to concede the co-op game', async ({ page, race }) => {
  await page.getByRole('button', { name: 'Request concession' }).click()
  await race.guest.getByRole('button', { name: 'Agree to concede' }).click()
  await expect(page.getByText('Both players conceded.')).toBeVisible()
  await expect(race.guest.getByText('Both players conceded.')).toBeVisible()
})

Then('both players see the loss in private co-op history', async ({ page, race }) => {
  for (const player of [page, race.guest]) {
    await player.getByRole('link', { name: 'View game history' }).click()
    await expect(player.getByRole('combobox', { name: 'View' })).toHaveValue('coop-history')
    await expect(player.getByRole('cell', { name: 'Loss' })).toBeVisible()
  }
})
