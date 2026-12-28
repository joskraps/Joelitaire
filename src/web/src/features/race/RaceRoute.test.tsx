import { act, cleanup, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { expect, test, vi } from 'vitest'
import { modes, renderArea, setupPlayerAreaTest } from '@/test/playerAreaTest'
import { initialGame } from '../solo/solo.fixture'

const server = setupPlayerAreaTest()

test('joins a Player Exhibition room, saves host settings, and receives lobby updates', async () => {
  let stream: EventTarget | undefined
  class TestStream extends EventTarget {
    constructor() {
      super()
      stream = this
    }
    close() {}
  }
  vi.stubGlobal('EventSource', TestStream)
  const id = '10000000-0000-0000-0000-000000000001'
  let room = {
    id, revision: '0001', startsAt: null, isHost: true, guestJoined: false, hostReady: false,
    guestReady: false, drawCount: 1, countdownMinutes: null as number | null, guaranteedSolvable: false,
  }
  let reads = 0
  let removed = false
  const url = '*/api/race/rooms/' + id
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, sameDealRace: { enabled: true, released: true, playable: true },
    })),
    http.post(url + '/join', () => HttpResponse.json(room)),
    http.get(url, () => {
      reads++
      return removed ? new HttpResponse(null, { status: 404 }) : HttpResponse.json(room)
    }),
    http.get(url + '/connection', () => new HttpResponse(null, { status: 204 })),
    http.post(url + '/connection', () => HttpResponse.json({ id, hostMilliseconds: 35, guestMilliseconds: null })),
    http.put(url + '/settings', async ({ request }) => {
      const settings = await request.json()
      expect(settings).toEqual({ drawCount: 3, countdownMinutes: 12, guaranteedSolvable: true })
      room = { ...room, revision: '0002', drawCount: 3, countdownMinutes: 12, guaranteedSolvable: true }
      return HttpResponse.json(room)
    }),
    http.put(url + '/ready', ({ request }) => {
      expect(new URL(request.url).searchParams.get('ready')).toBe('true')
      room = { ...room, revision: '0004', hostReady: true }
      return HttpResponse.json(room)
    }),
  )
  try {
    window.history.replaceState(null, '', '#race')
    renderArea()
    const user = userEvent.setup()
    const code = await screen.findByRole('textbox', { name: 'Invite code' })
    await user.type(code, 'bad-invite')
    await user.click(screen.getByRole('button', { name: 'Join race room' }))
    await screen.findByText('Enter a valid race invite code.')
    await user.clear(code)
    await user.type(code, id)
    await user.click(screen.getByRole('button', { name: 'Join race room' }))
    await screen.findByText('Waiting for a second player.')
    await screen.findByText(/Host connection .*35 ms/)
    await user.selectOptions(screen.getByLabelText('Draw'), '3')
    await user.selectOptions(screen.getByLabelText('Time mode'), 'countdown')
    await user.clear(screen.getByLabelText('Countdown minutes'))
    await user.type(screen.getByLabelText('Countdown minutes'), '12')
    await user.click(screen.getByLabelText('Guaranteed Solvable'))
    await user.click(screen.getByRole('button', { name: 'Save settings' }))
    await waitFor(() => expect(room.revision).toBe('0002'))

    room = { ...room, revision: '0003', guestJoined: true, guestReady: true }
    const push = (event: string, data: unknown) =>
      act(() => stream!.dispatchEvent(new MessageEvent(event, { data: JSON.stringify({ data }) })))
    push('race.lobby', room)
    await screen.findByText('Two players connected to the room.')
    push('race.connection', { id, hostMilliseconds: 40, guestMilliseconds: 175 })
    await screen.findByText(/Guest connection .*175 ms/)
    push('race.lobby', { ...room, revision: '0002', guestReady: false })
    expect(screen.getByText('Host not ready · Guest ready')).toBeTruthy()
    await user.click(screen.getByRole('button', { name: 'Ready' }))
    await screen.findByText('Host ready · Guest ready')

    const beforeReconnect = reads
    act(() => stream!.dispatchEvent(new Event('connected')))
    await waitFor(() => expect(reads).toBe(beforeReconnect + 1))
    removed = true
    act(() => stream!.dispatchEvent(new Event('connected')))
    await screen.findByText('Could not open this race room.')
    expect(screen.queryByText('Host ready · Guest ready')).toBeNull()
  } finally {
    cleanup()
    vi.stubGlobal('EventSource', undefined)
  }
})


test('blocks the direct race route when the mode is disabled', async () => {
  window.history.replaceState(null, '', '#race')
  renderArea()
  await screen.findByText('Race is currently unavailable.')
  expect(screen.queryByRole('button', { name: 'Create race room' })).toBeNull()
})

test('selects a bot difficulty from Bot Exhibition setup', async () => {
  server.use(http.get('*/api/modes', () => HttpResponse.json({
    ...modes, sameDealRace: { enabled: true, released: true, playable: true },
  })))
  renderArea()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('link', { name: 'Open Bot Exhibition' }))
  const standard = await screen.findByRole<HTMLInputElement>('radio', { name: 'Standard · 3 seconds per move' })
  expect(standard.checked).toBe(true)
  const quick = screen.getByRole<HTMLInputElement>('radio', { name: 'Quick · 2 seconds per move' })
  await user.click(quick)
  expect(quick.checked).toBe(true)
  expect(standard.checked).toBe(false)
})

test('starts a bot match and receives the board and bot progress without polling', async () => {
  let stream: EventTarget | undefined
  class TestStream extends EventTarget {
    constructor() {
      super()
      stream = this
    }
    close() {}
  }
  vi.stubGlobal('EventSource', TestStream)
  const now = new Date().toISOString()
  const match = {
    id: 'bot-test', revision: 0, startsAt: now, deadline: null, serverTime: now,
    clockStartedAt: null, countdownMinutes: 10,
    difficulty: 'quick', playerEndedAt: null, playerStatus: 'playing',
    botScore: 0, botFoundations: 0, botStatus: 'playing', winner: null, decidedBy: null, game: null,
  }
  let reads = 0
  let settled = false
  let committed = false
  let commandBody: unknown
  const result = { ...match, revision: 3, botScore: 10, botFoundations: 1,
    clockStartedAt: now, deadline: new Date(Date.parse(now) + 600_000).toISOString(),
    serverTime: new Date(Date.parse(now) + 5000).toISOString(),
    game: { ...initialGame, version: 1, stockCount: 23 } }
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, sameDealRace: { enabled: true, released: true, playable: true },
    })),
    http.post('*/api/race/bot/', async ({ request }) => {
      expect(await request.json()).toEqual({ difficulty: 'quick', drawCount: 1, countdownMinutes: 10, guaranteedSolvable: false })
      return HttpResponse.json(match, { status: 201 })
    }),
    http.get('*/api/race/bot/bot-test', () => {
      reads++
      return HttpResponse.json(committed ? result : match)
    }),
    http.get('*/api/profile/achievements', () => HttpResponse.json(settled ? [{
      id: 'bot-race-win', name: 'Bot Race Win', goal: 1, progress: 1, earnedGameId: match.id, earnedAt: now,
    }] : [])),
    http.post('*/api/race/bot/bot-test/actions', async ({ request }) => {
      const body = await request.json()
      if (!committed) {
        expect(body).toEqual({ action: 'draw', expectedVersion: 0, commandId: expect.any(String) })
        commandBody = body
        committed = true
        return HttpResponse.error()
      }
      expect(body).toEqual(commandBody)
      return HttpResponse.json(result)
    }),
  )
  try {
    window.history.replaceState(null, '', '#race/bot')
    renderArea({ id: 'player-1', username: 'player-one' })
    const user = userEvent.setup()
    await user.click(await screen.findByRole('radio', { name: 'Quick · 2 seconds per move' }))
    await user.click(screen.getByRole('button', { name: 'Start race' }))
    await screen.findByText(/Race starts in/)
    act(() => stream!.dispatchEvent(new MessageEvent('race.bot', { data: JSON.stringify({ data: {
      ...match, revision: 2, botScore: 10, botFoundations: 1, game: initialGame,
    } }) })))
    expect(await screen.findByText('Bot foundations 1 of 52')).toBeTruthy()
    expect(screen.getByText('Bot score 10')).toBeTruthy()
    expect(screen.getByText('Time remaining 10:00')).toBeTruthy()
    await user.click(screen.getByRole('button', { name: 'Draw from stock' }))
    const retry = await screen.findByRole('button', { name: 'Retry move' })
    expect(reads).toBe(1)
    act(() => stream!.dispatchEvent(new Event('connected')))
    await screen.findByRole('button', { name: 'Draw from stock', description: '23 in stock' })
    expect(screen.getByText('Time remaining 9:55')).toBeTruthy()
    await user.click(retry)

    await waitFor(() => expect(screen.queryByRole('button', { name: 'Retry move' })).toBeNull())
    expect(reads).toBe(2)
    settled = true
    act(() => stream!.dispatchEvent(new MessageEvent('race.bot', { data: JSON.stringify({ data: {
      ...result, revision: 4, winner: 'player', playerStatus: 'completed',
    } }) })))
    await screen.findByText('You won')
    await screen.findByRole('link', { name: 'Earned achievements: Bot Race Win' })
  } finally {
    cleanup()
    vi.stubGlobal('EventSource', undefined)
  }
})

test('recovers from an unavailable race and updates the board on a version conflict', async () => {
  vi.stubGlobal('EventSource', class extends EventTarget { close() {} })
  const id = 'bot-conflict'
  const now = new Date().toISOString()
  const match = {
    id, revision: 1, startsAt: now, serverTime: now, deadline: null, playerStatus: 'playing',
    botScore: 0, botFoundations: 0, botStatus: 'playing', winner: null,
    game: { ...initialGame, canUndo: true },
  }
  let reads = 0
  const moves: unknown[] = []
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, sameDealRace: { enabled: true, released: true, playable: true },
    })),
    http.get('*/api/race/bot/' + id, () => ++reads === 1
      ? new HttpResponse(null, { status: 503 })
      : HttpResponse.json(match)),
    http.post('*/api/race/bot/' + id + '/actions', async ({ request }) => {
      moves.push(await request.json())
      return moves.length === 1
        ? HttpResponse.json({
          ...match, revision: 2, game: { ...match.game, version: 1, stockCount: 23 },
        }, { status: 409 })
        : new HttpResponse(null, { status: 422 })
    }),
  )
  try {
    window.history.replaceState(null, '', '#race/bot/' + id)
    renderArea()
    const user = userEvent.setup()
    await user.click(await screen.findByRole('button', { name: 'Retry race' }))
    await user.click(await screen.findByRole('button', { name: 'Undo' }))
    const feedback = await screen.findByText('That move was rejected. The board is up to date.')
    const board = screen.getByRole('group', { name: 'Klondike board' })
    expect(board.compareDocumentPosition(feedback) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    await screen.findByRole('button', { name: 'Draw from stock', description: '23 in stock' })
    await user.click(screen.getByRole('button', { name: 'Concede' }))
    const keepPlaying = screen.getByRole('button', { name: 'Keep playing' })
    expect(document.activeElement).toBe(keepPlaying)
    await user.keyboard('{Escape}')
    expect(screen.queryByRole('button', { name: 'Confirm concession' })).toBeNull()
    await user.click(screen.getByRole('button', { name: 'Concede' }))
    await user.click(screen.getByRole('button', { name: 'Confirm concession' }))
    await screen.findByText('Could not send the move.')
    expect(moves).toEqual([
      { action: 'undo', expectedVersion: 0, commandId: expect.any(String) },
      { action: 'concede', expectedVersion: 1, commandId: expect.any(String) },
    ])
    expect(screen.queryByRole('button', { name: 'Retry move' })).toBeNull()
  } finally {
    cleanup()
    vi.stubGlobal('EventSource', undefined)
  }
})

test('offers the active bot match on the setup page', async () => {
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, sameDealRace: { enabled: true, released: true, playable: true },
    })),
    http.get('*/api/race/bot/active', () => HttpResponse.json({ id: 'saved-bot-race' })),
  )
  window.history.replaceState(null, '', '#race/bot')
  renderArea()
  expect((await screen.findByRole('link', { name: 'Resume bot race' })).getAttribute('href')).toBe('#race/bot/saved-bot-race')
})

test('enters a started player race and refreshes presence on reconnect and renders pushed progress', async () => {
  const id = '10000000-0000-0000-0000-000000000001'
  const now = new Date().toISOString()
  let stream: EventTarget | undefined
  class TestStream extends EventTarget {
    constructor() { super(); stream = this }
    close() {}
  }
  vi.stubGlobal('EventSource', TestStream)
  const match = {
    id, revision: '0001', startsAt: now, deadline: null, serverTime: now,
    playerEndedAt: null, playerStatus: 'playing', opponentScore: 0, opponentFoundations: 0,
    opponentStatus: 'playing', winner: null, decidedBy: null, game: null,
  }
  let presenceReports = 0
  let removed = false
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, sameDealRace: { enabled: true, released: true, playable: true },
    })),
    http.get(`*/api/race/rooms/${id}`, () => HttpResponse.json({
      id, startsAt: now, revision: '0001', isHost: true, guestJoined: true, hostReady: true, guestReady: true,
      drawCount: 1, countdownMinutes: null, guaranteedSolvable: false,
    })),
    http.get(`*/api/race/rooms/${id}/connection`, () => new HttpResponse(null, { status: 204 })),
    http.post(`*/api/race/rooms/${id}/connection`, () => HttpResponse.json({ id, hostMilliseconds: 30, guestMilliseconds: 180 })),
    http.get(`*/api/race/rooms/${id}/match`, () => removed ? new HttpResponse(null, { status: 404 }) : HttpResponse.json(match)),
    http.post(`*/api/race/rooms/${id}/match/presence`, () => {
      presenceReports++
      return new HttpResponse(null, { status: 204 })
    }),
  )
  try {
    window.history.replaceState(null, '', `#race/${id}`)
    renderArea()
    await screen.findByText(/Race starts in/)
    act(() => stream!.dispatchEvent(new Event('connected')))
    await waitFor(() => expect(presenceReports).toBe(1))
    act(() => stream!.dispatchEvent(new Event('error')))
    act(() => stream!.dispatchEvent(new Event('connected')))
    await waitFor(() => expect(presenceReports).toBe(2))
    act(() => stream!.dispatchEvent(new MessageEvent('race.player', { data: JSON.stringify({ data: {
      ...match, revision: '0002', opponentScore: 10, opponentFoundations: 1, opponentStatus: 'reconnecting',
      game: initialGame,
    } }) })))
    await screen.findByRole('button', { name: 'Draw from stock' })
    expect(screen.getByText('Opponent score 10')).toBeTruthy()
    expect(screen.getByText('Opponent foundations 1 of 52')).toBeTruthy()
    expect(screen.getByText('Opponent reconnecting')).toBeTruthy()

    act(() => stream!.dispatchEvent(new MessageEvent('race.player', { data: JSON.stringify({ data: {
      ...match, revision: '0003', game: initialGame, playerStatus: 'conceded', playerEndedAt: now,
      clockStartedAt: new Date(Date.parse(now) + 5000).toISOString(),
      deadline: new Date(Date.parse(now) + 65_000).toISOString(), countdownMinutes: 1,
    } }) })))
    expect(await screen.findByText('Time remaining 1:00')).toBeTruthy()
    removed = true
    act(() => stream!.dispatchEvent(new Event('connected')))
    await screen.findByRole('button', { name: 'Retry race' })
    expect(screen.queryByRole('button', { name: 'Draw from stock' })).toBeNull()
  } finally {
    cleanup()
    vi.stubGlobal('EventSource', undefined)
  }
})

test('shows both connection measurements before a player race starts', async () => {
  const id = '10000000-0000-0000-0000-000000000002'
  class TestStream extends EventTarget {
    close() {}
  }
  vi.stubGlobal('EventSource', TestStream)
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, sameDealRace: { enabled: true, released: true, playable: true },
    })),
    http.get(`*/api/race/rooms/${id}`, () => HttpResponse.json({
      id, startsAt: null, revision: '0001', isHost: true, guestJoined: true, hostReady: false, guestReady: false,
      drawCount: 3, countdownMinutes: null, guaranteedSolvable: true,
    })),
    http.get(`*/api/race/rooms/${id}/connection`, () => new HttpResponse(null, { status: 204 })),
    http.post(`*/api/race/rooms/${id}/connection`, () => HttpResponse.json({ id, hostMilliseconds: 40, guestMilliseconds: 340 })),
  )
  try {
    window.history.replaceState(null, '', `#race/${id}`)
    renderArea()
    expect(await screen.findByText('Host connection Good · 40 ms')).toBeTruthy()
    expect(screen.getByText('Guest connection Slow · 340 ms')).toBeTruthy()
    expect(screen.getByRole<HTMLInputElement>('checkbox', { name: 'Guaranteed Solvable' }).checked).toBe(true)
  } finally {
    cleanup()
    vi.stubGlobal('EventSource', undefined)
  }
})

test('shows room creation throttling and keeps the lobby available', async () => {
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({ ...modes, sameDealRace: { enabled: true, released: true, playable: true } })),
    http.post('*/api/race/rooms/', () => new HttpResponse(null, { status: 429 })),
  )
  window.history.replaceState(null, '', '#race')
  renderArea()
  await userEvent.setup().click(await screen.findByRole('button', { name: 'Create race room' }))
  await screen.findByText('Too many room requests. Wait a moment and try again.')
})
