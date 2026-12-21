import { expect } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { registerPlayer, test } from './fixtures.js'

const { When, Then } = createBdd(test)

When('the player searches for a second player and sends a friend request', async ({ page, race }) => {
  const username = await registerPlayer(race.guest)
  await page.setViewportSize({ width: 320, height: 700 })
  await page.getByRole('button', { name: 'Account menu' }).click()
  await page.getByRole('menuitem', { name: 'Friends' }).click()
  await page.getByLabel('Username').fill(username)
  await page.getByRole('button', { name: 'Find player' }).click()
  await page.getByRole('button', { name: 'Send friend request' }).click()
  await expect(page.getByText('Friend request sent.')).toBeVisible()
  expect(await page.locator('.app-header').evaluate(header => header.scrollWidth <= header.clientWidth)).toBe(true)
})

Then('the second player accepts their friend request', async ({ race, page }) => {
  await race.guest.getByRole('link', { name: 'Friends, 1 notification' }).click()
  await race.guest.getByRole('button', { name: 'Accept request' }).click()
  await expect(race.guest.getByText('Friend request accepted.')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Invite to game' })).toBeVisible()
  await expect(page.getByText('Online', { exact: false })).toBeVisible()
})

When('the first player invites the friend to a competition', async ({ page }) => {
  await page.getByRole('combobox', { name: 'Game' }).selectOption('competition')
  await page.getByRole('button', { name: 'Invite to game' }).click()
  await expect(page.getByText('Game invitation sent.')).toBeVisible()
})

Then('the friend accepts the invitation and both players open the same room', async ({ page, race }) => {
  await expect(race.guest.getByRole('link', { name: 'Friends, 1 notification' })).toBeVisible()
  await race.guest.getByRole('button', { name: 'Accept invitation' }).click()
  await expect(race.guest.getByRole('heading', { name: 'Shared-board competition' })).toBeVisible()
  await page.getByRole('button', { name: 'Open room' }).click()
  await expect(page.getByRole('heading', { name: 'Shared-board competition' })).toBeVisible()
  expect(await page.getByLabel('Share invite code').inputValue()).toBe(await race.guest.getByLabel('Share invite code').inputValue())
  await expect(page.getByText('Both players connected')).toBeVisible()
  await expect(race.guest.getByText('Both players connected')).toBeVisible()
})
