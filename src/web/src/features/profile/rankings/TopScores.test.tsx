import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { expect, test } from 'vitest'
import { renderArea, setupPlayerAreaTest } from '@/test/playerAreaTest'

const server = setupPlayerAreaTest()

test('shows ranked scores by mode, draw count, and timer independently of recent history', async () => {
  const game = { id: 'best', outcome: 'won', completedAt: '2026-12-01T12:00:00Z', drawCount: 1, score: 120, timedOut: false }
  const timeout = { ...game, id: 'timeout', outcome: 'lost', score: -20, timedOut: true }
  server.use(
    http.get('*/api/profile/solo-history', () => HttpResponse.json({ games: [], hasMore: false })),
    http.get('*/api/profile/top-scores', () => HttpResponse.json([{
      mode: 'singlePlayer',
      configurations: [
        { drawCount: 1, timed: false, timerMinutes: null, scores: [game] },
        { drawCount: 3, timed: true, timerMinutes: 3, scores: [game, timeout] },
        { drawCount: 3, timed: true, timerMinutes: 5, scores: [timeout] },
        { drawCount: 3, timed: true, timerMinutes: null, scores: [timeout] },
      ],
    }])),
  )
  window.history.replaceState(null, '', '#history')
  renderArea()

  await userEvent.setup().selectOptions(await screen.findByRole('combobox', { name: 'View' }), 'solo-scores')
  expect(screen.queryByRole('region', { name: 'Completed solo games' })).toBeNull()
  const scores = within(screen.getByRole('region', { name: 'Top 10 scores' }))
  await scores.findByRole('heading', { name: 'Single Player' })
  expect(scores.getByText('Draw one · Untimed · Best 120')).toBeTruthy()
  expect(scores.getByText('Draw three · 5 minutes · Best -20')).toBeTruthy()
  expect(scores.getByText('Draw three · Timed (duration unavailable) · Best -20')).toBeTruthy()
  await userEvent.setup().click(scores.getByText('Draw three · 3 minutes · Best 120'))
  const table = within(scores.getByRole('table', { name: 'Draw three · 3 minutes' }))
  expect(table.getAllByRole('row').slice(1).map((row) =>
    within(row).getAllByRole('cell').slice(0, 3).map((cell) => cell.textContent),
  )).toEqual([['1', '120', 'Win'], ['2', '-20', 'Loss · time expired']])
})

test('retries top scores independently of recent history', async () => {
  let attempts = 0
  server.use(
    http.get('*/api/profile/solo-history', () => HttpResponse.json({ games: [], hasMore: false })),
    http.get('*/api/profile/top-scores', () => attempts++ === 0
      ? new HttpResponse(null, { status: 503 }) : HttpResponse.json([])),
  )
  window.history.replaceState(null, '', '#history')
  renderArea()
  const user = userEvent.setup()
  await user.selectOptions(await screen.findByRole('combobox', { name: 'View' }), 'solo-scores')
  await user.click(await screen.findByRole('button', { name: 'Retry top scores' }))
  await screen.findByText('No scored games yet.')
})
