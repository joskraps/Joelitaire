import { expect } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { test } from './fixtures.js'

const { When, Then } = createBdd(test)

When('the player opens Achievements from the account menu', async ({ page }) => {
  await page.getByRole('button', { name: 'Account menu' }).click()
  await page.getByRole('menuitem', { name: 'Achievements' }).click()
})

Then('all badges are locked and there are no leaderboard awards', async ({ page }) => {
  await expect(page.getByRole('heading', { name: 'Achievements', level: 1 })).toBeVisible()
  await expect(page.getByText('0 of 29 earned')).toBeVisible()
  await expect(page.getByRole('contentinfo').getByRole('link', { name: /^Earned achievements:/ })).toHaveCount(0)
  await expect(page.getByRole('heading', { name: 'Leaderboard awards' })).toBeVisible()
  await expect(page.getByText('Place in the top three', { exact: false })).toBeVisible()
  await expect(page.getByRole('heading', { name: 'Next milestones' })).toBeVisible()
  await expect(page.getByRole('article', { name: 'Ten Wins', exact: true })).toHaveCount(0)
  await page.getByText('Show all badges', { exact: true }).click()
  for (const name of ['First Win', 'Triple Draw', 'Beat the Clock', 'Ten Wins', 'Fifty Wins',
    'Daily Clear', 'Weekly Clear', 'Bot Race Win', 'Bot Race Clear', 'Player Race Win', 'Player Race Clear',
    'Ranked Race Win', 'Ranked Race Clear', 'Better Together', 'In Sync', 'Dynamic Duo', 'Team Player', 'First Challenger', 'Foundation Finisher', 'Tactical Victory', 'Board Champion', 'First Challenge', 'Foundation Builder', 'One Pass',
    'Draw Three Clear', 'Tableau Explorer', 'Balanced Foundations', 'Challenge Regular', 'Challenge Veteran']) {
    const badge = page.getByRole('article', { name, exact: true })
    await expect(badge.getByText('Locked', { exact: false })).toBeVisible()
    await expect(badge.getByRole('progressbar')).toHaveAttribute('value', '0')
  }
})

When('the player views the status bar with earned badges and medals on a narrow screen', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 568 })
  await page.route('**/api/profile/achievements', route => route.fulfill({ json: [
    { id: 'first-win', name: 'First Win', earnedGameId: '1' },
    { id: 'triple-draw', name: 'Triple Draw', earnedGameId: '2' },
    { id: 'daily-clear', name: 'Daily Clear', earnedGameId: '3' },
    { id: 'weekly-clear', name: 'Weekly Clear', earnedGameId: '4' },
  ] }))
  await page.route('**/api/profile/placement-awards', route => route.fulfill({ json: [
    { mode: 'daily-solo', rank: 1, periodStart: '2026-01-06T00:00:00Z' },
    { mode: 'weekly-solo', rank: 2, periodStart: '2026-01-05T00:00:00Z' },
    { mode: 'ranked-race', rank: 3, periodStart: '2026-01-05T00:00:00Z' },
  ] }))
  await page.reload()
})

Then('both types of artwork and the overflow count fit beside server latency', async ({ page }) => {
  const footer = page.getByRole('contentinfo')
  const preview = footer.getByRole('link', { name: 'Earned achievements: First Win, Triple Draw, Gold medal, Silver medal, 3 more' })
  await expect(preview.locator('svg')).toHaveCount(4)
  await expect(preview.getByText('+3')).toBeVisible()
  const latency = footer.getByText('Server latency')
  await expect(latency).toBeVisible()
  const previewBox = (await preview.boundingBox())!
  const latencyBox = (await latency.boundingBox())!
  expect(previewBox.x + previewBox.width).toBeLessThan(latencyBox.x)
  expect(await footer.evaluate(element => element.scrollWidth)).toBeLessThanOrEqual(320)
})
