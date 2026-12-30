import { expect } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { test } from './fixtures.js'

const { Then } = createBdd(test)

Then('the homepage and guide are readable with JavaScript disabled', async ({ browser, baseURL }) => {
  const context = await browser.newContext({ baseURL, javaScriptEnabled: false })
  try {
    const publicPage = await context.newPage()
    await publicPage.goto('/')
    await expect(publicPage.getByRole('heading', { name: 'Play Klondike Solitaire' })).toBeVisible()
    await expect(publicPage.locator('link[rel=canonical]')).toHaveAttribute('href', baseURL + '/')
    await publicPage.getByRole('link', { name: 'How to play', exact: true }).click()
    await expect(publicPage.getByRole('heading', { name: 'How to play Klondike Solitaire' })).toBeVisible()
    await expect(publicPage.getByRole('heading', { name: 'Choose draw one or draw three' })).toBeVisible()
    await expect(publicPage.locator('link[rel=canonical]')).toHaveAttribute('href', baseURL + '/how-to-play/')
    await expect(publicPage.getByRole('link', { name: 'Play Solitaire' })).toHaveAttribute('href', '/play/')
  } finally {
    await context.close()
  }
})

Then('both public pages are listed in the sitemap', async ({ request, baseURL }) => {
  const sitemap = await request.get('/sitemap.xml')
  expect(sitemap.ok()).toBe(true)
  expect(sitemap.headers()['content-type']).toContain('xml')
  expect((await sitemap.text()).match(/<loc>[^<]+<\/loc>/g)).toEqual([
    `<loc>${baseURL}/</loc>`,
    `<loc>${baseURL}/how-to-play/</loc>`,
  ])
})

Then('they can open the game from the homepage', async ({ page }) => {
  await page.getByRole('link', { name: 'Play Solitaire' }).click()
  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible()
  await page.goBack()
  await expect(page.getByRole('heading', { name: 'Play Klondike Solitaire' })).toBeVisible()
})

Then('an existing account help link opens the same game route', async ({ page }) => {
  await page.goto('/?source=test#support')
  await expect(page).toHaveURL(/\/play\/\?source=test#support$/)
  await expect(page.getByRole('heading', { name: 'Support', exact: true })).toBeVisible()
})
