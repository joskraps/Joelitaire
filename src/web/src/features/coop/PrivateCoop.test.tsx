import { act, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { expect, test, vi } from 'vitest'
import { modes, renderArea, setupPlayerAreaTest } from '@/test/playerAreaTest'
import { initialBoard } from '../gameplay/board.fixture'
import type { CoopRoom } from './coopApi'

const server = setupPlayerAreaTest()
const id = '51c31cb1-d6c2-4f13-9131-e4df2370c74b'
const base = '*/api/coop/'
const enabled = { enabled: true, released: true, playable: true }

function enableCoop() {
  server.use(http.get('*/api/modes', () => HttpResponse.json({ ...modes, privateCoop: enabled })))
}

test('creates a room, readies, starts, alternates turns and leaves with confirmation', async () => {
  enableCoop()
  let stream: EventTarget
  vi.stubGlobal('EventSource', class extends EventTarget {
    constructor() { super(); stream = this }
    close() {}
  })
  let room: CoopRoom = {
    id, version: 0, status: 'lobby', isHost: true, guestJoined: false, hostReady: false, guestReady: false,
    yourTurn: false, partnerConnected: false, youConcede: false, partnerConcedes: false, game: null,
  }
  let firstPass = true
  server.use(
    http.get(base, () => HttpResponse.json([])),
    http.post(base, () => HttpResponse.json(room)),
    http.get(base + id, () => HttpResponse.json(room)),
    http.post(base + id + '/presence', () => HttpResponse.json(room)),
    http.post(base + id + '/actions', async ({ request }) => {
      const command = await request.json() as { action: string; expectedVersion: number }
      expect(command.expectedVersion).toBe(room.version)
      if (command.action === 'pass' && firstPass) { firstPass = false; return HttpResponse.error() }
      room = { ...room, version: room.version + 1 }
      if (command.action === 'ready') room = { ...room, hostReady: true }
      if (command.action === 'start') room = { ...room, status: 'playing', yourTurn: true, partnerConnected: true,
        game: { ...initialBoard, tableau: [[null], ...initialBoard.tableau.slice(1)] } }
      if (command.action === 'flip') room = { ...room, yourTurn: false, game: initialBoard }
      if (command.action === 'pass') room = { ...room, yourTurn: false }
      if (command.action === 'leave') room = { ...room, status: 'abandoned' }
      return HttpResponse.json(room)
    }),
  )
  renderArea()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('link', { name: 'Open Private co-op' }))
  await user.click(await screen.findByRole('button', { name: 'Create private room' }))
  await screen.findByText('Waiting for a second player.')
  const lobby = within(screen.getByRole('region', { name: 'Private room' }))
  expect(lobby.getByRole<HTMLInputElement>('textbox', { name: 'Invite code' }).value).toBe(id)
  await user.click(lobby.getByRole('button', { name: 'Copy invite link' }))
  await lobby.findByText('Invite link copied.')
  expect(new URL(await navigator.clipboard.readText()).hash).toBe(`#/coop?invite=${id}`)
  expect(lobby.getByRole<HTMLButtonElement>('button', { name: 'Start co-op' }).disabled).toBe(true)
  await user.click(screen.getByRole('button', { name: 'Ready' }))
  await screen.findByText(/Host ready/)
  room = { ...room, version: 2, guestJoined: true, guestReady: true }
  act(() => stream!.dispatchEvent(new Event('coop.changed')))
  await screen.findByText('Both players connected')
  await user.click(screen.getByRole('button', { name: 'Start co-op' }))
  await screen.findByText(/Your turn/)
  await user.click(screen.getByRole('button', { name: 'Flip card in column 1' }))
  await screen.findByText(/Partner’s turn/)
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Draw from stock' }).disabled).toBe(true)
  room = { ...room, version: room.version + 1, yourTurn: true }
  act(() => stream!.dispatchEvent(new Event('coop.changed')))
  await screen.findByText(/Your turn/)
  await user.click(screen.getByRole('button', { name: 'Pass turn' }))
  await user.click(await screen.findByRole('button', { name: 'Retry action' }))
  await screen.findByText(/Partner’s turn/)
  await user.click(screen.getByRole('button', { name: 'Leave game' }))
  await user.click(screen.getByRole('button', { name: 'Confirm leave' }))
  await screen.findByText('Game abandoned.')
  expect(screen.getByRole('link', { name: 'View game history' }).getAttribute('href')).toBe('#history?view=coop-history')
})

test('validates an invite and resumes rooms from the list', async () => {
  enableCoop()
  vi.stubGlobal('EventSource', class extends EventTarget { close() {} })
  server.use(
    http.get(base, () => HttpResponse.json([id])),
    http.post(base + id + '/join', () => new HttpResponse(null, { status: 409 })),
    http.get(base + id, () => new HttpResponse(null, { status: 404 })),
  )
  window.history.replaceState(null, '', '#coop')
  renderArea()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Join private room' }))
  await screen.findByText('Enter a valid invite code.')
  await user.type(screen.getByLabelText('Invite code'), id)
  await user.click(screen.getByRole('button', { name: 'Join private room' }))
  await screen.findByText('Could not open the private room.')
  await user.click(screen.getByRole('link', { name: /Resume room/ }))
  await screen.findByRole('button', { name: 'Retry room' })
})

test('clears an unavailable room when the realtime stream reconnects after account deletion', async () => {
  enableCoop()
  let stream: EventTarget
  let removed = false
  vi.stubGlobal('EventSource', class extends EventTarget {
    constructor() { super(); stream = this }
    close() {}
  })
  const room: CoopRoom = {
    id, version: 1, status: 'lobby', isHost: false, guestJoined: true, hostReady: false, guestReady: false,
    yourTurn: false, partnerConnected: false, youConcede: false, partnerConcedes: false, game: null,
  }
  server.use(
    http.get(base + id, () => removed ? new HttpResponse(null, { status: 404 }) : HttpResponse.json(room)),
    http.post(base + id + '/presence', () => removed ? new HttpResponse(null, { status: 404 }) : HttpResponse.json(room)),
  )
  window.history.replaceState(null, '', '#coop/' + id)
  renderArea()
  await screen.findByRole('button', { name: 'Ready' })
  removed = true
  act(() => stream!.dispatchEvent(new Event('connected')))
  await screen.findByText('Could not open the room.')
  expect(screen.queryByRole('button', { name: 'Ready' })).toBeNull()
})

test('shows separate co-op results and abandoned history', async () => {
  server.use(
    http.get('*/api/profile', () => HttpResponse.json({
      solo: { wins: 0, losses: 0, draws: 0, finished: 0, winRate: null },
      botExhibition: { wins: 0, losses: 0, draws: 0, finished: 0, winRate: null },
      playerExhibition: { wins: 0, losses: 0, draws: 0, finished: 0, winRate: null },
      privateCoop: { wins: 3, losses: 1, abandoned: 2, finished: 6, winRate: .75 },
    })),
    http.get('*/api/profile/solo-history', () => HttpResponse.json({ games: [], hasMore: false })),
    http.get('*/api/profile/coop-history', () => HttpResponse.json({
      games: [{ id, completedAt: '2026-12-18T00:00:00Z', outcome: 'abandoned' }], hasMore: false,
    })),
  )
  window.history.replaceState(null, '', '#stats')
  renderArea()
  const card = within(await screen.findByRole('article', { name: 'Private co-op' }))
  expect(card.getByText('75%')).toBeTruthy()
  expect(card.getByText('Abandoned')).toBeTruthy()
  act(() => { window.location.hash = '#history'; window.dispatchEvent(new HashChangeEvent('hashchange')) })
  await userEvent.setup().selectOptions(await screen.findByRole('combobox', { name: 'View' }), 'coop-history')
  await screen.findByRole('cell', { name: 'Abandoned' })
})

test('explains private room join throttling', async () => {
  enableCoop()
  server.use(http.get(base, () => HttpResponse.json([])), http.post(base + id + '/join', () => new HttpResponse(null, { status: 429 })))
  window.history.replaceState(null, '', '#coop')
  renderArea()
  const user = userEvent.setup()
  await user.type(await screen.findByLabelText('Invite code'), id)
  await user.click(screen.getByRole('button', { name: 'Join private room' }))
  await screen.findByText('Too many room requests. Wait a moment and try again.')
})
