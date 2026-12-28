import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { HashRouter } from 'react-router'
import { Provider } from 'react-redux'
import { expect, test, vi } from 'vitest'
import { modes, renderArea, setupPlayerAreaTest } from '@/test/playerAreaTest'

import { rankedApi } from './rankedApi'
import { PlayerArea } from '@/app/PlayerArea'
import { createAppStore } from '@/app/store'
import { initialBoard } from '../../gameplay/board.fixture'

const server = setupPlayerAreaTest()

test('acknowledges the loaded ranked screen and shows the board on scheduled reveal', async () => {
  const id = '51c31cb1-d6c2-4f13-9131-e4df2370c74b'
  const url = '*/api/race/ranked/' + id + '/match'
  const now = new Date().toISOString()
  const deadline = new Date(Date.now() + 600_000).toISOString()
  let stream: EventTarget | undefined
  let acknowledged = false
  let ready = false
  const originalEventSource = globalThis.EventSource
  vi.stubGlobal('EventSource', class extends EventTarget {
    constructor() { super(); stream = this }
    close() {}
  })
  try {
    server.use(
      http.get('*/api/modes', () => HttpResponse.json({
        ...modes, rankedRace: { enabled: true, released: true, playable: true },
      })),
      http.get(url, () => HttpResponse.json({
        id, revision: ready ? '0002' : '0001', serverTime: now,
        startsAt: acknowledged ? now : null, deadline: acknowledged ? deadline : null,
        clockStartedAt: acknowledged ? now : null, countdownMinutes: 10, playerStatus: 'playing',
        opponentScore: 0, opponentFoundations: 0, opponentStatus: 'playing',
        game: ready ? { ...initialBoard, version: 0, score: 0, canUndo: false } : null,
      })),
      http.post(url + '/presence', () => {
        acknowledged = true
        ready = true
        return new HttpResponse(null, { status: 204 })
      }),
    )
    window.history.replaceState(null, '', '#ranked/' + id)
    renderArea()
    await screen.findByText('Waiting for both game screens to load…')
    expect(acknowledged).toBe(false)
    expect(screen.queryByRole('button', { name: 'Draw from stock' })).toBeNull()
    act(() => stream?.dispatchEvent(new Event('connected')))
    await screen.findByRole('button', { name: 'Draw from stock' })
    expect(acknowledged).toBe(true)
    expect(screen.getByRole('timer', { name: 'Time remaining' })).toBeTruthy()
  } finally {
    vi.stubGlobal('EventSource', originalEventSource)
  }
})

test('joins and leaves the queue and recovers from a rejected queue request', async () => {
  let status = 'idle'
  let joins = 0
  const commands: unknown[] = []
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, rankedRace: { enabled: true, released: true, playable: true },
    })),
    http.get('*/api/race/ranked/queue', () => HttpResponse.json({ status })),
    http.post('*/api/race/ranked/queue', async ({ request }) => {
      const command = await request.json() as { action: string }
      commands.push(command)
      if (command.action === 'join' && ++joins === 1) return new HttpResponse(null, { status: 409 })
      status = command.action === 'join' ? 'waiting' : 'idle'
      return HttpResponse.json({ status })
    }),
    http.get('*/api/race/ranked/standings', () => HttpResponse.json({
      week: '2026-12-14', currentWeek: '2026-12-14', resetAt: '2026-12-21', isFinal: false, standings: [],
    })),
  )
  window.history.replaceState(null, '', '#ranked')
  renderArea()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Join ranked queue' }))
  await screen.findByText('Could not update the queue. Try again.')
  await user.click(screen.getByRole('button', { name: 'Join ranked queue' }))
  await screen.findByText('Waiting for an eligible opponent…')
  await user.click(screen.getByRole('button', { name: 'Leave queue' }))
  await screen.findByRole('button', { name: 'Join ranked queue' })
  expect(commands).toEqual([{ action: 'join' }, { action: 'join' }, { action: 'leave' }])
})

test('retries Ranked Race standings and browses pages and completed weeks', async () => {
  let reads = 0
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, rankedRace: { enabled: true, released: true, playable: true },
    })),
    http.get('*/api/race/ranked/queue', () => HttpResponse.json({ status: 'idle' })),
    http.get('*/api/race/ranked/standings', ({ request }) => {
      if (++reads === 1) return new HttpResponse(null, { status: 503 })
      const params = new URL(request.url).searchParams
      const week = params.get('week')
      const page = params.get('page')
      return HttpResponse.json({
        week: week ?? '2026-12-14', currentWeek: '2026-12-14', resetAt: '2026-12-21', isFinal: Boolean(week),
        standings: week || page === '2' ? [] : Array.from({ length: 20 }, (_, index) => ({
          rank: index + 1, displayName: 'Racer ' + (index + 1), points: 60 - index,
          wins: 20, draws: 0, losses: 0, isYou: false, inPage: true,
        })),
      })
    }),
  )
  window.history.replaceState(null, '', '#ranked')
  renderArea()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Retry standings' }))
  await screen.findByRole('cell', { name: 'Racer 20' })
  await user.click(screen.getByRole('button', { name: 'Next page' }))
  await screen.findByText('No ranked results on this page.')
  expect(screen.getByRole('navigation', { name: 'Standings pagination' }).textContent).toContain('Page 2')
  await user.click(screen.getByRole('button', { name: 'Previous page' }))
  await screen.findByRole('cell', { name: 'Racer 20' })
  await user.click(screen.getByRole('button', { name: 'Previous week' }))
  await screen.findByText('Week of 2026-12-07 UTC · Final')
  await user.click(screen.getByRole('button', { name: 'Next week' }))
  await screen.findByText('Week of 2026-12-14 UTC · In progress')
})


test('blocks direct entry when Ranked Race is disabled', async () => {
  server.use(http.get('*/api/modes', () => HttpResponse.json({
    ...modes, rankedRace: { enabled: false, released: true, playable: false },
  })))
  window.history.replaceState(null, '', '#ranked')
  renderArea()
  await screen.findByText('Ranked Race is currently unavailable.')
})

test('accepts the current ready offer and waits for the opponent', async () => {
  let accepted = false
  const readyUntil = new Date(Date.now() + 30_000).toISOString()
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, rankedRace: { enabled: true, released: true, playable: true },
    })),
    http.get('*/api/race/ranked/queue', () => HttpResponse.json({ status: 'ready', offerId: 'offer', readyUntil, accepted })),
    http.post('*/api/race/ranked/queue', async ({ request }) => {
      expect(await request.json()).toEqual({ action: 'accept', offerId: 'offer' })
      accepted = true
      return HttpResponse.json({ status: 'ready', offerId: 'offer', accepted })
    }),
    http.get('*/api/race/ranked/standings', () => HttpResponse.json({
      week: '2026-12-14', currentWeek: '2026-12-14', resetAt: '2026-12-21', isFinal: false, standings: [],
    })),
  )
  window.history.replaceState(null, '', '#ranked')
  renderArea()
  expect((await screen.findByRole('timer', { name: 'Time to accept' })).textContent).toMatch(/\d+ seconds left/)
  await userEvent.setup().click(await screen.findByRole('button', { name: 'Accept match' }))
  await screen.findByText('Waiting for opponent to accept.')
  expect(screen.queryByRole('timer', { name: 'Time to accept' })).toBeNull()
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Accept match' }).disabled).toBe(true)
})

test('opens the ladder when a completed match still appears in the cached queue', async () => {
  const accountId = 'player-1'
  const matchId = '480ad654-82ff-4f07-b4b3-754544565b69'
  const store = createAppStore()
  await store.dispatch(rankedApi.util.upsertQueryData('rankedQueue', accountId, {
    status: 'match', matchId, accepted: true,
  }))
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, rankedRace: { enabled: true, released: true, playable: true },
    })),
    http.get('*/api/race/ranked/queue', () => HttpResponse.json({ status: 'idle' })),
    http.get('*/api/race/ranked/standings', () => HttpResponse.json({
      week: '2026-12-14', currentWeek: '2026-12-14', resetAt: '2026-12-21', isFinal: false,
      standings: [{ rank: 1, displayName: 'Player', points: 1, wins: 0, draws: 1, losses: 0, isYou: true, inPage: true }],
    })),
  )
  window.history.replaceState(null, '', '#ranked')
  render(<Provider store={store}><HashRouter><PlayerArea accountId={accountId} /></HashRouter></Provider>)
  await screen.findByRole('button', { name: 'Join ranked queue' })
  await screen.findByText('Your rank 1 · 1 points')
  expect(window.location.hash).toBe('#ranked')
})

test('shows server cooldown without queue actions, then handles a rate-limited retry', async () => {
  let coolingDown = true
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({ ...modes, rankedRace: { enabled: true, released: true, playable: true } })),
    http.get('*/api/race/ranked/queue', () => HttpResponse.json(coolingDown
      ? { status: 'cooldown', retryAt: '2026-12-21T12:00:00Z' } : { status: 'idle' })),
    http.post('*/api/race/ranked/queue', () => new HttpResponse(null, { status: 429 })),
    http.get('*/api/race/ranked/standings', () => HttpResponse.json({ week: '2026-12-14', currentWeek: '2026-12-14', resetAt: '2026-12-21', isFinal: false, standings: [] })),
  )
  window.history.replaceState(null, '', '#ranked')
  renderArea()
  await screen.findByText(/Ready check cooldown. You can join again at/)
  expect(screen.queryByRole('button', { name: 'Join ranked queue' })).toBeNull()
  coolingDown = false
  await userEvent.setup().click(await screen.findByRole('button', { name: 'Join ranked queue' }, { timeout: 3000 }))
  await screen.findByText('Too many queue requests. Wait a moment and try again.')
})
