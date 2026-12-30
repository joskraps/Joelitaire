import { expect } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { test } from './fixtures.js'

const { Given, When, Then } = createBdd(test)

Given('a player registers an account for deletion', async ({ page, recovery }) => {
  await page.goto('/play/')
  await page.getByRole('button', { name: 'Create account' }).click()
  await page.getByLabel('Username').fill(recovery.username)
  await page.getByLabel('Password', { exact: true }).fill(recovery.oldPassword)
  await page.getByRole('button', { name: 'Register', exact: true }).click()
  await expect(page.getByRole('link', { name: /^(Play Solitaire|New game)$/ })).toBeVisible()
})

When('the player confirms permanent deletion in Profile', async ({ page, recovery }) => {
  await page.getByRole('button', { name: 'Account menu' }).click()
  await page.getByRole('menuitem', { name: 'Profile' }).click()
  await page.getByRole('button', { name: 'Delete account', exact: true }).click()
  await expect(page.getByRole('button', { name: 'Permanently delete account' })).toBeDisabled()
  await page.getByLabel('Password to delete account').fill(recovery.oldPassword)
  await page.getByLabel('Type DELETE to confirm').fill('DELETE')
  await page.getByRole('button', { name: 'Permanently delete account' }).click()
  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible()
})

Then('the deleted credentials are rejected and a fresh account can use the same username', async ({ page, recovery }) => {
  await page.getByLabel('Username').fill(recovery.username)
  await page.getByLabel('Password', { exact: true }).fill(recovery.oldPassword)
  await page.getByRole('button', { name: 'Sign in', exact: true }).click()
  await expect(page.getByText(/Username or password is incorrect/)).toBeVisible()
  await page.getByRole('button', { name: 'Create account' }).click()
  await page.getByLabel('Username').fill(recovery.username)
  await page.getByLabel('Password', { exact: true }).fill(recovery.newPassword)
  await page.getByRole('button', { name: 'Register', exact: true }).click()
  await expect(page.getByRole('link', { name: /^(Play Solitaire|New game)$/ })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Continue playing' })).toHaveCount(0)
})
