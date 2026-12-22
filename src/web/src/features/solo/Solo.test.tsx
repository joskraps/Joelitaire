import { createAppStore } from '../../app/store'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { delay, http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import { Provider } from 'react-redux'
import { afterAll, afterEach, beforeAll, expect, test, vi } from 'vitest'
import { Solo } from './Solo'
import { initialGame } from './solo.fixture'


const soloUrl = '*/api/solo'
const gameUrl = `${soloUrl}/${initialGame.id}`
const savedGameKey = 'joelitaire.solo.game.player-1'
const server = setupServer(
  http.post(`${soloUrl}/`, () => HttpResponse.json(initialGame, { status: 201 })),
  http.get(gameUrl, () => HttpResponse.json(initialGame)),
)

beforeAll(() => {
  const NodeRequest = globalThis.Request
  // Browsers resolve relative fetch URLs against the page. Node requires an absolute URL.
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
  sessionStorage.clear()
})
afterAll(() => {
  server.close()
  vi.unstubAllGlobals()
})

function renderSolo() {
  return render(<Provider store={createAppStore()}><Solo accountId="player-1" /></Provider>)
}

test('deals, draws, and resumes the same game after remounting', async () => {
  const drawn = { ...initialGame, version: 1, stockCount: 23, wasteCount: 1, wasteTop: { rank: 7, suit: 'clubs' } }
  server.use(http.post(`${gameUrl}/actions`, async ({ request }) => {
    expect(await request.json()).toEqual({ action: 'draw', commandId: expect.any(String), expectedVersion: 0 })
    return HttpResponse.json(drawn)
  }))
  const user = userEvent.setup()
  const view = renderSolo()

  await user.click(screen.getByRole('button', { name: 'Deal cards' }))
  await user.click(await screen.findByRole('button', { name: 'Draw from stock' }))
  await screen.findByRole('button', { name: '7 of clubs, waste' })
  view.unmount()
  server.use(http.get(gameUrl, () => HttpResponse.json(drawn)))

  renderSolo()

  await screen.findByRole('button', { name: '7 of clubs, waste' })
  expect(screen.getByRole('button', { name: 'Draw from stock', description: '23 in stock' })).toBeTruthy()
})

test('renders the server reveal and covers the card again on undo', async () => {
  sessionStorage.setItem(savedGameKey, initialGame.id)
  const revealed = {
    ...initialGame,
    version: 1,
    canUndo: true,
    tableau: [initialGame.tableau[0], [{ rank: 8, suit: 'spades' }], ...initialGame.tableau.slice(2)],
    foundations: [null, { rank: 1, suit: 'diamonds' }, null, null],
  }
  server.use(http.post(`${gameUrl}/actions`, async ({ request }) => {
    const command = await request.json()
    if (command && typeof command === 'object' && 'action' in command && command.action === 'undo') {
      expect(command).toEqual({ action: 'undo', commandId: expect.any(String), expectedVersion: 1 })
      return HttpResponse.json({ ...initialGame, version: 2 })
    }
    expect(command).toEqual({
      action: 'move', commandId: expect.any(String), expectedVersion: 0, from: { pile: 'tableau', index: 1 },
      to: { pile: 'foundation', index: 1 }, count: 1,
    })
    return HttpResponse.json(revealed)
  }))
  const user = userEvent.setup()
  renderSolo()

  await screen.findByRole('img', { name: 'Face-down card' })
  await user.dblClick(screen.getByRole('button', { name: 'A of diamonds, column 2' }))
  await screen.findByRole('button', { name: '8 of spades, column 2' })
  expect(screen.queryByRole('img', { name: 'Face-down card' })).toBeNull()

  await user.click(screen.getByRole('button', { name: 'Undo' }))
  await screen.findByRole('img', { name: 'Face-down card' })
  expect(screen.queryByRole('button', { name: '8 of spades, column 2' })).toBeNull()
  expect(screen.getByRole('button', { name: 'A of diamonds, column 2' })).toBeTruthy()
})

test.each([400, 409])('handles HTTP %i without applying the rejected action locally', async (status) => {
  sessionStorage.setItem(savedGameKey, initialGame.id)
  let reads = 0
  server.use(
    http.post(`${gameUrl}/actions`, () => new HttpResponse(null, { status })),
    http.get(gameUrl, () => HttpResponse.json({ ...initialGame, stockCount: reads++ === 0 ? 24 : 22 })),
  )
  renderSolo()
  await userEvent.setup().click(await screen.findByRole('button', { name: 'Draw from stock' }))

  await screen.findByText(status === 409 ? /The board changed/ : /That action isn’t allowed/)
  if (status === 409) await screen.findByRole('button', { name: 'Draw from stock', description: '22 in stock' })
  else expect(screen.getByRole('button', { name: 'Draw from stock', description: '24 in stock' })).toBeTruthy()
  expect(reads).toBe(status === 409 ? 2 : 1)
})

test('offers a fresh deal when the saved deal has expired', async () => {
  sessionStorage.setItem(savedGameKey, initialGame.id)
  server.use(
    http.get(gameUrl, () => new HttpResponse(null, { status: 404 })),
    http.post(`${soloUrl}/`, () => HttpResponse.json({ ...initialGame, id: 'fresh-deal' }, { status: 201 })),
  )
  renderSolo()
  await screen.findByText(/This saved deal is unavailable/)
  const user = userEvent.setup()
  await user.click(screen.getByRole('button', { name: 'New deal' }))
  await user.click(screen.getByRole('button', { name: 'Deal cards' }))
  await screen.findByRole('button', { name: 'Draw from stock' })
})

test('requires confirmation to concede and displays the recorded loss', async () => {
  sessionStorage.setItem(savedGameKey, initialGame.id)
  let submissions = 0
  server.use(http.post(`${gameUrl}/actions`, async ({ request }) => {
    submissions++
    expect(await request.json()).toEqual({ action: 'concede', commandId: expect.any(String), expectedVersion: 0 })
    return HttpResponse.json({ ...initialGame, version: 1, outcome: 'lost' })
  }))
  const user = userEvent.setup()
  renderSolo()

  await user.click(await screen.findByRole('button', { name: 'Concede' }))
  await user.click(screen.getByRole('button', { name: 'Keep playing' }))
  expect(submissions).toBe(0)
  await user.click(screen.getByRole('button', { name: 'Concede' }))
  await user.click(screen.getByRole('button', { name: 'Confirm concession' }))

  await screen.findByText('You conceded this deal.')
  expect(screen.getByRole('button', { name: 'New deal' })).toBeTruthy()
  expect(submissions).toBe(1)
})

test('opens gameplay Help with keyboard controls and Klondike rules', async () => {
  sessionStorage.setItem(savedGameKey, initialGame.id)
  renderSolo()
  const help = await screen.findByRole('button', { name: 'Help' })
  const dialog = screen.getByRole<HTMLDialogElement>('dialog', { hidden: true })
  // jsdom does not implement the native dialog presentation methods.
  dialog.showModal = () => { dialog.open = true }

  await userEvent.setup().click(help)

  expect(screen.getByRole('dialog', { name: 'How to play' })).toBe(dialog)
  expect(screen.getByText(/Use Tab to reach a card/)).toBeTruthy()
  expect(screen.getByText(/Complete all four foundations to win/)).toBeTruthy()
  screen.getByRole('button', { name: 'Close' }).focus()
  dialog.open = false
  fireEvent(dialog, new Event('close'))
  expect(document.activeElement).toBe(help)
})

test('announces only badges tied to the win just played', async () => {
  sessionStorage.setItem(savedGameKey, initialGame.id)
  const won = { ...initialGame, version: 1, outcome: 'won' }
  server.use(
    http.post(`${gameUrl}/actions`, () => HttpResponse.json(won)),
    http.get('*/api/profile/achievements', () => HttpResponse.json([
      { id: 'first-win', name: 'First Win', earnedGameId: 'older-game' },
      { id: 'triple-draw', name: 'Triple Draw', earnedGameId: initialGame.id },
      { id: 'ten-wins', name: 'Ten Wins', earnedGameId: initialGame.id },
    ])),
  )
  const view = renderSolo()
  await userEvent.setup().click(await screen.findByRole('button', { name: 'Draw from stock' }))
  await screen.findByText('You won this deal.')
  await screen.findByText(/Triple Draw, Ten Wins/)
  expect(screen.queryByText(/First Win/)).toBeNull()

  view.unmount()
  server.use(http.get(gameUrl, () => HttpResponse.json(won)))
  renderSolo()
  await screen.findByText('You won this deal.')
  expect(screen.queryByText('Badges earned')).toBeNull()
})

test('displays a server-recorded win and offers a new deal', async () => {
  sessionStorage.setItem(savedGameKey, initialGame.id)
  server.use(http.get(gameUrl, () => HttpResponse.json({ ...initialGame, outcome: 'won' })))
  renderSolo()

  await screen.findByText('You won this deal.')
  expect(screen.getByRole('button', { name: 'New deal' })).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Concede' })).toBeNull()
})
test('holds a timed Draw Three game at its full duration until the first stock draw', async () => {
  const timed = {
    ...initialGame, drawCount: 3, timerMinutes: 5,
    serverTime: '2026-12-08T12:00:10Z', deadline: '2026-12-08T12:05:10Z',
  }
  server.use(http.post(`${soloUrl}/`, async ({ request }) => {
    expect(await request.json()).toEqual({ drawCount: 3, timerMinutes: 5 })
    return HttpResponse.json({ ...timed, deadline: null, serverTime: '2026-12-08T12:00:00Z' }, { status: 201 })
  }), http.post(`${gameUrl}/actions`, () => HttpResponse.json({ ...timed, version: 1, stockCount: 21 })))
  const user = userEvent.setup()
  renderSolo()
  await user.click(screen.getByRole('radio', { name: 'Draw three' }))
  await user.click(screen.getByRole('checkbox', { name: 'Use a timer' }))
  expect(screen.getByRole<HTMLInputElement>('spinbutton', { name: 'Minutes' }).value).toBe('3')
  await user.clear(screen.getByRole('spinbutton', { name: 'Minutes' }))
  await user.type(screen.getByRole('spinbutton', { name: 'Minutes' }), '5')
  await user.click(screen.getByRole('button', { name: 'Deal cards' }))

  const timer = await screen.findByRole('timer', { name: 'Time remaining' })
  expect(timer.textContent).toBe('5:00')
  expect(screen.getByText(/Single Player · Draw three/)).toBeTruthy()
  const originalNow = Date.now.bind(Date)
  const clock = vi.spyOn(Date, 'now').mockImplementation(() => originalNow() + 10_000)
  try {
    await user.click(screen.getByRole('button', { name: 'Draw from stock' }))
    await screen.findByRole('button', { name: 'Draw from stock', description: '21 in stock' })
    expect(screen.getByRole('timer', { name: 'Time remaining' }).textContent).toBe('5:00')
  } finally {
    clock.mockRestore()
  }
})

test('displays the server score after a recycle and after undo', async () => {
  sessionStorage.setItem(savedGameKey, initialGame.id)
  const before = { ...initialGame, stockCount: 0, wasteCount: 24, score: 15 }
  server.use(
    http.get(gameUrl, () => HttpResponse.json(before)),
    http.post(`${gameUrl}/actions`, async ({ request }) => {
      const command = await request.json()
      if (command && typeof command === 'object' && 'action' in command && command.action === 'undo') {
        expect(command).toEqual({ action: 'undo', commandId: expect.any(String), expectedVersion: 1 })
        return HttpResponse.json({ ...before, version: 2 })
      }
      expect(command).toEqual({ action: 'recycle', commandId: expect.any(String), expectedVersion: 0 })
      return HttpResponse.json({ ...before, stockCount: 24, wasteCount: 0, score: -5, canUndo: true, version: 1 })
    }),
  )
  const user = userEvent.setup()
  renderSolo()
  await user.click(await screen.findByRole('button', { name: 'Recycle waste' }))
  await screen.findByText('-5')
  await user.click(screen.getByRole('button', { name: 'Undo' }))
  await screen.findByText('15')
})

test('refreshes at zero and displays the server-recorded timeout', async () => {
  sessionStorage.setItem(savedGameKey, initialGame.id)
  let reads = 0
  const readyToExpire = {
    ...initialGame, deadline: '2026-12-08T12:00:00Z', serverTime: '2026-12-08T12:00:00Z', score: 25,
  }
  server.use(http.get(gameUrl, () => HttpResponse.json(reads++ === 0
    ? readyToExpire
    : { ...readyToExpire, outcome: 'lost', version: 1, timedOut: true })))
  renderSolo()

  await screen.findByText('Time ran out.')
  expect(screen.getByText('25')).toBeTruthy()
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Draw from stock' }).disabled).toBe(true)
})

test('retries the same command when the move committed and its acknowledgment was lost', async () => {
  sessionStorage.setItem(savedGameKey, initialGame.id)
  const drawn = { ...initialGame, version: 1, stockCount: 23 }
  let submitted: unknown
  let requests = 0
  server.use(http.post(`${gameUrl}/actions`, async ({ request }) => {
    const body = await request.json()
    if (++requests === 1) {
      expect(body).toEqual({ action: 'draw', expectedVersion: 0, commandId: expect.any(String) })
      submitted = body
      return HttpResponse.error()
    }
    expect(body).toEqual(submitted)
    return HttpResponse.json(drawn)
  }))
  renderSolo()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Draw from stock' }))
  const retry = await screen.findByRole('button', { name: 'Retry move' })
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Draw from stock' }).disabled).toBe(true)
  await user.click(retry)
  await screen.findByRole('button', { name: 'Draw from stock', description: '23 in stock' })
  expect(requests).toBe(2)
  expect(screen.queryByRole('button', { name: 'Retry move' })).toBeNull()
})
test('validates timer duration and keeps the selected settings after a failed deal request', async () => {
  let attempts = 0
  server.use(http.post(`${soloUrl}/`, async ({ request }) => {
    expect(await request.json()).toEqual({ drawCount: 3, timerMinutes: 5 })
    if (++attempts === 1) {
      await delay(50)
      return new HttpResponse(null, { status: 500 })
    }
    return HttpResponse.json(initialGame, { status: 201 })
  }))
  const user = userEvent.setup()
  renderSolo()
  await user.click(screen.getByRole('radio', { name: 'Draw three' }))
  await user.click(screen.getByRole('checkbox', { name: 'Use a timer' }))
  const minutes = screen.getByRole<HTMLInputElement>('spinbutton', { name: /Minutes/ })
  await user.clear(minutes)
  await user.type(minutes, '31')
  expect(minutes.getAttribute('aria-invalid')).toBe('true')
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Deal cards' }).disabled).toBe(true)
  expect(attempts).toBe(0)
  await user.clear(minutes)
  await user.type(minutes, '5')
  await user.click(screen.getByRole('button', { name: 'Deal cards' }))
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Dealing…' }).disabled).toBe(true)
  await screen.findByText('Could not reach the game server. Try again.')
  expect(screen.getByRole<HTMLInputElement>('radio', { name: 'Draw three' }).checked).toBe(true)
  expect(minutes.value).toBe('5')
  await user.click(screen.getByRole('button', { name: 'Deal cards' }))
  await screen.findByRole('button', { name: 'Draw from stock' })
})
