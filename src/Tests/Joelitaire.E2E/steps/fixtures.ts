import { randomUUID } from 'node:crypto'
import { expect, type Page } from '@playwright/test'
import { test as base } from 'playwright-bdd'

type BoardSnapshot = { stock: string | null; waste: string[] }
export type DrawCommand = { action: string; expectedVersion: number; commandId: string }
export type MatchSnapshot = {
  startsAt: string
  deadline: string
  playerStatus: string
  playerEndedAt: string | null
  game: {
    version: number
    stockCount: number
    score: number
    wasteCount: number
    wasteCards: unknown[]
    tableau: unknown[][]
    foundations: unknown[]
  }
}
type Race = {
  guest: Page
  tableau: string[]
  resumeUrl: string
  savedBoard?: BoardSnapshot
  lostDraw?: {
    command: DrawCommand
    status: number
    committed: MatchSnapshot
  }
}

type Recovery = { username: string; email: string; oldPassword: string; newPassword: string }

export const test = base.extend<{ savedBoard: { afterDraw?: BoardSnapshot }; race: Race; recovery: Recovery }>({
  savedBoard: async ({}, use) => {
    await use({})
  },
  race: async ({ browser, baseURL }, use) => {
    const guestContext = await browser.newContext({ baseURL })
    try {
      await use({ guest: await guestContext.newPage(), tableau: [], resumeUrl: '' })
    } finally {
      await guestContext.close()
    }
  },
  recovery: async ({}, use) => {
    const unique = randomUUID()
    await use({
      username: 'recovery-' + unique,
      email: unique + '@example.test',
      oldPassword: 'Old-password-' + unique,
      newPassword: 'New-password-' + unique,
    })
  },
})

export async function registerPlayer(page: Page) {
  await page.goto('/play/')
  await page.getByRole('button', { name: 'Create account' }).click()
  const username = 'e2e-' + randomUUID()
  await page.getByLabel('Username').fill(username)
  await page.getByLabel('Password').fill('E2e!' + randomUUID())
  await page.getByRole('button', { name: 'Register', exact: true }).click()
  await expect(page.getByRole('link', { name: /^(Play Solitaire|New game)$/ })).toBeVisible()
  return username
}

export async function goHome(page: Page) {
  await page.getByRole('link', { name: 'Joelitaire home', exact: true }).click()
}

export async function openHistory(page: Page, view?: string) {
  await goHome(page)
  await page.getByRole('link', { name: 'Game history' }).click()
  if (view) await page.getByRole('combobox', { name: 'View' }).selectOption(view)
}

export async function concedeSolo(page: Page) {
  await page.getByRole('button', { name: 'Concede', exact: true }).click()
  await page.getByRole('button', { name: 'Confirm concession' }).click()
  await expect(page.getByText('You conceded this deal.')).toBeVisible()
}

export async function readTableau(page: Page) {
  const cards = page.getByRole('button', { name: /, column [1-7]$/ })
  await expect(cards).toHaveCount(7)
  return cards.evaluateAll(items => items.map(card => card.getAttribute('aria-label')!))
}

export const drawButton = (page: Page) => page.getByRole('button', { name: 'Draw from stock' })
export const stockControl = (page: Page) => page.getByRole('button', { name: /^(Draw from stock|Recycle waste)$/ })
export const wasteCards = (page: Page) => page.getByRole('group', { name: 'Waste cards' }).locator('[aria-label]')

export async function readBoard(page: Page): Promise<BoardSnapshot> {
  const stock = await stockControl(page).evaluate(button =>
    button.ownerDocument.getElementById(button.getAttribute('aria-describedby')!)?.textContent ?? null,
  )
  const waste = await wasteCards(page).evaluateAll(cards => cards.map(card => card.getAttribute('aria-label')!))
  return { stock, waste }
}

