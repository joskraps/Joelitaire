import { act, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { expect, test, vi } from 'vitest'
import { modes, renderArea, setupPlayerAreaTest } from '@/test/playerAreaTest'
import { initialBoard } from '../gameplay/board.fixture'
import type { CoopRoom } from './coopApi'

const server = setupPlayerAreaTest()
const id = '51c31cb1-d6c2-4f13-9131-e4df2370c74b'
const enabled = { enabled: true, released: true, playable: true }

test('competition opens independently and presents individual scores and a result', async () => {
  vi.stubGlobal('EventSource', class extends EventTarget { close() {} })
  let room: CoopRoom = {
    id, version: 4, status: 'playing', isHost: true, guestJoined: true, hostReady: true, guestReady: true,
    yourTurn: true, partnerConnected: true, youConcede: false, partnerConcedes: false,
    game: initialBoard, yourScore: 15, opponentScore: 10,
  }
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({ ...modes, sharedBoardCompetition: enabled })),
    http.get('*/api/competition/', () => HttpResponse.json([id])),
    http.get('*/api/competition/' + id, () => HttpResponse.json(room)),
    http.post('*/api/competition/' + id + '/presence', () => HttpResponse.json(room)),
    http.post('*/api/competition/' + id + '/actions', async ({ request }) => {
      const action = await request.json() as { action: string }
      expect(action.action).toBe('pass')
      room = { ...room, version: 5, status: 'won', yourTurn: false }
      return HttpResponse.json(room)
    }),
  )
  renderArea()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('link', { name: 'Open Shared-board competition' }))
  await user.click(await screen.findByRole('link', { name: /Resume room/ }))
  await screen.findByRole('heading', { name: 'Shared-board competition' })
  expect((await screen.findByText('15')).textContent).toBe('15')
  expect(screen.getByText('10')).toBeTruthy()
  await user.click(screen.getByRole('button', { name: 'Pass turn' }))
  await screen.findByText('You won!')
})

test('shows competition history and stats separately', async () => {
  const empty = { wins: 0, losses: 0, draws: 0, finished: 0, winRate: null }
  server.use(
    http.get('*/api/profile', () => HttpResponse.json({
      solo: empty, botExhibition: empty, playerExhibition: empty,
      sharedBoardCompetition: { wins: 3, losses: 1, draws: 2, abandoned: 1, finished: 7, winRate: .75 },
    })),
    http.get('*/api/profile/solo-history', () => HttpResponse.json({ games: [], hasMore: false })),
    http.get('*/api/profile/competition-history', () => HttpResponse.json({
      games: [{ id, completedAt: '2026-12-18T00:00:00Z', outcome: 'draw', yourScore: 20, opponentScore: 20, decidedBy: 'passes' }],
      hasMore: false,
    })),
  )
  window.history.replaceState(null, '', '#stats')
  renderArea()
  const card = within(await screen.findByRole('article', { name: 'Shared-board competition' }))
  expect(card.getByText('75%')).toBeTruthy()
  expect(card.getByText('Abandoned')).toBeTruthy()
  act(() => { window.location.hash = '#history'; window.dispatchEvent(new HashChangeEvent('hashchange')) })
  await userEvent.setup().selectOptions(await screen.findByRole('combobox', { name: 'View' }), 'competition-history')
  await screen.findByRole('cell', { name: 'Draw' })
  expect(screen.getAllByRole('cell', { name: '20' })).toHaveLength(2)
  expect(screen.getByRole('cell', { name: 'passes' })).toBeTruthy()
})
