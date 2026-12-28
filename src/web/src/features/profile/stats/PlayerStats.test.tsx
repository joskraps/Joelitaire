import { cleanup, render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import { Provider } from 'react-redux'
import { HashRouter } from 'react-router'
import { afterAll, afterEach, beforeAll, expect, test, vi } from 'vitest'
import { createAppStore } from '../../../app/store'
import { PlayerStats } from './PlayerStats'
import { emptyModeResults, emptyProfile } from './profile.fixture'
import { Solo } from '../../solo/Solo'
import { initialGame } from '../../solo/solo.fixture'

const endpoint = '*/api/profile'
const server = setupServer()

beforeAll(() => {
  const NodeRequest = globalThis.Request
  vi.stubGlobal('Request', class extends NodeRequest {
    constructor(input: RequestInfo | URL, init?: RequestInit) {
      super(typeof input === 'string' ? new URL(input, window.location.href) : input, init)
    }
  })
  server.listen({ onUnhandledRequest: 'error' })
})
afterEach(() => {
  cleanup()
  server.resetHandlers()
})
afterAll(() => {
  server.close()
  vi.unstubAllGlobals()
})

function renderResults() {
  render(<Provider store={createAppStore()}><HashRouter><PlayerStats accountId="player-1" /></HashRouter></Provider>)
}

test('shows an undefined win rate before the first completed game', async () => {
  server.use(http.get(endpoint, () => HttpResponse.json(emptyProfile)))
  renderResults()
  expect(await screen.findAllByText('No finished games yet.')).toHaveLength(3)
  const solo = within(screen.getByRole('article', { name: 'Single Player' }))
  expect(solo.getByText('—')).toBeTruthy()
})

test('shows separate totals and win rates across all three game modes', async () => {
  server.use(http.get(endpoint, () => HttpResponse.json({
    solo: { ...emptyModeResults, wins: 2, losses: 1, finished: 3, winRate: 2 / 3 },
    botExhibition: { wins: 0, losses: 0, draws: 3, finished: 3, winRate: null },
    playerExhibition: { wins: 1, losses: 1, draws: 1, finished: 3, winRate: 0.5 },
  })))
  renderResults()
  await screen.findByText('66.7%')
  const solo = within(screen.getByRole('article', { name: 'Single Player' }))
  const bot = within(screen.getByRole('article', { name: 'Bot Exhibition' }))
  const player = within(screen.getByRole('article', { name: 'Player Exhibition' }))
  expect(solo.getByText('Wins').nextElementSibling?.textContent).toBe('2')
  expect(bot.getByText('Draws').nextElementSibling?.textContent).toBe('3')
  expect(bot.getByText('—')).toBeTruthy()
  expect(player.getByText('50%')).toBeTruthy()
  expect(bot.getByRole('link', { name: 'View Bot Exhibition history' }).getAttribute('href')).toBe('#history?view=bot-history')
})

test('shows separate current and all-time ranked solo scores, including zero and unavailable values', async () => {
  server.use(http.get(endpoint, () => HttpResponse.json({
    ...emptyProfile,
    rankedSolo: {
      daily: { current: null, allTime: { score: 2475, rank: 3 } },
      weekly: { current: { score: 0, rank: 8 }, allTime: { score: 2500, rank: 2 } },
    },
  })))
  renderResults()
  const daily = within(await screen.findByRole('article', { name: 'Daily Solo' }))
  expect(screen.getByRole('region', { name: 'Game results' })).toBeTruthy()
  expect(screen.getByRole('region', { name: 'Ranked Solo' })).toBeTruthy()
  const weekly = within(screen.getByRole('article', { name: 'Weekly Solo' }))
  expect(daily.getByText('Today’s high score').nextElementSibling?.textContent).toBe('—')
  expect(daily.getByText('All-time high score').nextElementSibling?.textContent).toBe('2475')
  expect(daily.getByText('All-time rank').nextElementSibling?.textContent).toBe('3')
  expect(weekly.getByText('This week’s high score').nextElementSibling?.textContent).toBe('0')
  expect(weekly.getByText('This week’s rank').nextElementSibling?.textContent).toBe('8')
  expect(weekly.getByText('All-time high score').nextElementSibling?.textContent).toBe('2500')
  expect(weekly.getByText('All-time rank').nextElementSibling?.textContent).toBe('2')
})

test('retries a failed results request', async () => {
  let attempts = 0
  server.use(http.get(endpoint, () => attempts++ === 0
    ? new HttpResponse(null, { status: 503 })
    : HttpResponse.json({ ...emptyProfile, solo: { ...emptyModeResults, wins: 1, finished: 1, winRate: 1 } })))
  renderResults()
  await userEvent.setup().click(await screen.findByRole('button', { name: 'Retry results' }))
  await screen.findByText('100%')
})

test('refreshes solo totals after the server records a concession', async () => {
  let losses = 0
  server.use(
    http.get(endpoint, () => HttpResponse.json({ ...emptyProfile, solo: { ...emptyModeResults, losses, finished: losses, winRate: losses ? 0 : null } })),
    http.post('*/api/solo/', () => HttpResponse.json(initialGame, { status: 201 })),
    http.post(`*/api/solo/${initialGame.id}/actions`, async ({ request }) => {
      expect(await request.json()).toEqual({ commandId: expect.any(String), expectedVersion: 0, action: 'concede' })
      losses++
      return HttpResponse.json({ ...initialGame, version: 1, outcome: 'lost' })
    }),
  )
  const user = userEvent.setup()
  render(
    <Provider store={createAppStore()}>
      <HashRouter><PlayerStats accountId="player-1" />
      <Solo accountId="player-1" /></HashRouter>
    </Provider>,
  )
  try {
    await screen.findAllByText('—')
    await user.click(screen.getByRole('button', { name: 'Deal cards' }))
    await user.click(await screen.findByRole('button', { name: 'Concede' }))
    await user.click(screen.getByRole('button', { name: 'Confirm concession' }))
    await screen.findByText('You conceded this deal.')
    await screen.findByText('0%')
    expect(within(screen.getByRole('article', { name: 'Single Player' })).getByText('Losses').nextElementSibling?.textContent).toBe('1')
  } finally {
    sessionStorage.clear()
  }
})
