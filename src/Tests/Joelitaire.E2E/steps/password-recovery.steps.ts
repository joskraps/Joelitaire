import { expect, type Page } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { test } from './fixtures.js'

const { Given, When, Then } = createBdd(test)
const inbox = 'http://127.0.0.1:18026'

async function emailLink(email: string, subject: string) {
  let link: string | undefined
  await expect.poll(async () => {
    const list = await fetch(inbox + '/api/v1/messages')
    if (!list.ok) return false
    const data = await list.json() as {
      messages: { ID: string; Subject: string; To: { Address: string }[] }[]
    }
    const message = data.messages.find(item => item.Subject === subject && item.To.some(to => to.Address === email))
    if (!message) return false
    const detail = await fetch(inbox + '/api/v1/message/' + encodeURIComponent(message.ID))
    if (!detail.ok) return false
    const { HTML } = await detail.json() as { HTML: string }
    link = HTML.match(/href="([^"]+)"/)?.[1]?.replaceAll('&amp;', '&')
    return Boolean(link)
  }, { timeout: 15_000 }).toBe(true)
  return link!
}

async function fillSignIn(page: Page, username: string, password: string) {
  await page.getByLabel('Username').fill(username)
  await page.getByLabel('Password', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Sign in', exact: true }).click()
}

Given('a player has a confirmed email and two signed-in browsers', async ({ page, race, recovery }) => {
  await page.goto('/play/')
  await page.getByRole('button', { name: 'Create account' }).click()
  await page.getByLabel('Username').fill(recovery.username)
  await page.getByLabel('Password', { exact: true }).fill(recovery.oldPassword)
  await page.getByLabel('Email address').fill(recovery.email)
  await page.getByRole('button', { name: 'Register', exact: true }).click()
  await expect(page.getByText('Confirm your email before playing or linking a sign-in provider.')).toBeVisible()
  await page.goto(await emailLink(recovery.email, 'Confirm your Joelitaire email'))
  await page.getByRole('button', { name: 'Confirm email address' }).click()
  await expect(page.getByText('Email confirmed.')).toBeVisible()
  await page.getByRole('link', { name: 'Continue to Joelitaire' }).click()
  await expect(page.getByRole('heading', { name: 'Profile', exact: true })).toBeVisible()
  await expect(page.getByLabel('Email address')).not.toBeEditable()
  await expect(page.getByRole('button', { name: 'Save email' })).toHaveCount(0)

  await race.guest.goto('/play/')
  await fillSignIn(race.guest, recovery.username, recovery.oldPassword)
  await expect(race.guest.getByRole('link', { name: /^(Play Solitaire|New game)$/ })).toBeVisible()
})

When('the player signs out in one browser and resets their password through the emailed link', async ({ page, recovery }) => {
  await page.getByRole('button', { name: 'Account menu' }).click()
  await page.getByRole('menuitem', { name: 'Sign out' }).click()
  await page.getByRole('link', { name: 'Forgot password?' }).click()
  await page.getByLabel('Username').fill(recovery.username)
  await page.getByRole('button', { name: 'Send reset link' }).click()
  await expect(page.getByText(/If your account has a confirmed email/)).toBeVisible()
  await page.goto(await emailLink(recovery.email, 'Reset your Joelitaire password'))
  await page.getByLabel('New password', { exact: true }).fill(recovery.newPassword)
  await page.getByLabel('Confirm new password').fill(recovery.newPassword)
  await page.getByRole('button', { name: 'Reset password' }).click()
  await expect(page.getByText('Password reset. Sign in with your new password.')).toBeVisible()
})

Then('the other browser\'s session is revoked', async ({ race }) => {
  const session = await race.guest.request.get('/api/account/session')
  expect(session.status()).toBe(401)
})

Then('the player can sign in with the new password', async ({ page, recovery }) => {
  await page.getByRole('link', { name: 'Back to sign in' }).click()
  await fillSignIn(page, recovery.username, recovery.oldPassword)
  await expect(page.getByText(/Username or password is incorrect/)).toBeVisible()
  await fillSignIn(page, recovery.username, recovery.newPassword)
  await expect(page.getByRole('link', { name: /^(Play Solitaire|New game)$/ })).toBeVisible()
})
