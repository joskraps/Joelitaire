import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { expect, test } from 'vitest'
import { initialGame } from '../solo.fixture'
import { modes, renderArea, setupPlayerAreaTest } from '@/test/playerAreaTest'

const server = setupPlayerAreaTest()

test('retries the weekly overview, pages standings, and recovers from a failed start', async () => {
  const gameId = '10000000-0000-0000-0000-000000000001'
  let reads = 0
  let starts = 0
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, weeklySolo: { enabled: true, released: true, playable: true },
    })),
    http.get('*/api/solo/weekly/', ({ request }) => {
      if (++reads === 1) return new HttpResponse(null, { status: 503 })
      const page = new URL(request.url).searchParams.get('page')
      return HttpResponse.json({
        week: '2026-12-14T00:00:00Z', currentWeek: '2026-12-14T00:00:00Z', resetAt: '2026-12-21T00:00:00Z',
        activeGameId: null, attemptsRemaining: 3,
        standings: page === '2' ? [] : Array.from({ length: 20 }, (_, index) => ({
          rank: index + 1, displayName: 'Player ' + (index + 1), score: 2500 - index, isYou: false, inPage: true,
        })),
      })
    }),
    http.post('*/api/solo/weekly/', () => ++starts === 1
      ? new HttpResponse(null, { status: 409 })
      : HttpResponse.json({ gameId, isDaily: false })),
    http.get('*/api/solo/weekly/' + gameId, () => HttpResponse.json({ ...initialGame, id: gameId })),
  )
  window.history.replaceState(null, '', '#weekly')
  renderArea()
  await screen.findByText(/your 10-minute timer starts when you start a ranked run/i)
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Retry' }))
  await screen.findByRole('cell', { name: 'Player 20' })
  await user.click(screen.getByRole('button', { name: 'Next page' }))
  await screen.findByText('No ranked results on this page.')
  await user.click(screen.getByRole('button', { name: 'Previous page' }))
  await screen.findByRole('cell', { name: 'Player 20' })
  await user.click(screen.getByRole('button', { name: 'Start ranked run' }))
  await screen.findByText('Could not start a ranked run. Check your remaining attempts and try again.')
  await user.click(screen.getByRole('button', { name: 'Start ranked run' }))
  await screen.findByRole('button', { name: 'Draw from stock' })
  expect(window.location.hash).toBe('#/weekly/' + gameId)
})


test('keeps the Weekly Solo route unavailable when the server flag is off', async () => {
  server.use(http.get('*/api/modes', () => HttpResponse.json({
    ...modes, weeklySolo: { enabled: false, released: true, playable: false },
  })))
  window.history.replaceState(null, '', '#weekly')
  renderArea()
  await screen.findByText('Weekly Solo is currently unavailable.')
})

test('shows attempts and a personal ranking, and can browse the previous UTC week', async () => {
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, weeklySolo: { enabled: true, released: true, playable: true },
    })),
    http.get('*/api/solo/weekly/', ({ request }) => HttpResponse.json({
      week: (new URL(request.url).searchParams.get('week') ?? '2026-12-14') + 'T00:00:00Z',
      currentWeek: '2026-12-14T00:00:00Z', resetAt: '2026-12-21T00:00:00Z',
      activeGameId: null, attemptsRemaining: 0,
      standings: [{ rank: 1, score: 2010, displayName: 'You', isYou: true, inPage: true }],
    })),
  )
  window.history.replaceState(null, '', '#weekly')
  renderArea()
  await screen.findByText('Your rank 1 · Best score 2010')
  expect(screen.getByRole('row', { name: /1 You \(you\) 2010/ }).getAttribute('data-current-player')).toBe('true')
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Start ranked run' }).disabled).toBe(true)
  await userEvent.setup().click(screen.getByRole('button', { name: 'Previous week' }))
  await screen.findByText('Week of 2026-12-07 UTC')
})

test.each([
  { attemptsRemaining: 3, label: '3 of 3 attempts remaining' },
  { attemptsRemaining: 2, label: '2 of 3 attempts remaining' },
  { attemptsRemaining: 1, label: '1 of 3 attempts remaining' },
  { attemptsRemaining: 0, label: '0 of 3 attempts remaining' },
])('shows $label and can browse the previous UTC day', async ({ attemptsRemaining, label }) => {
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, weeklySolo: { enabled: false, released: true, playable: false },
      dailySolo: { enabled: true, released: true, playable: true },
    })),
    http.get('*/api/solo/daily/', ({ request }) => HttpResponse.json({
      week: (new URL(request.url).searchParams.get('week') ?? '2026-12-15') + 'T00:00:00Z',
      currentWeek: '2026-12-15T00:00:00Z', resetAt: '2026-12-16T00:00:00Z',
      activeGameId: null, attemptsRemaining, standings: [],
    })),
  )
  window.history.replaceState(null, '', '#daily')
  renderArea()
  await screen.findByText('Day of 2026-12-15 UTC')
  const standings = within(screen.getByRole('region', { name: 'Daily standings' }))
  const period = within(standings.getByRole('navigation', { name: 'Standings period' }))
  expect(period.getByRole<HTMLButtonElement>('button', { name: 'Next day' }).disabled).toBe(true)
  expect(standings.getByText('No ranked results on this page.')).toBeTruthy()
  expect(standings.queryByRole('navigation', { name: 'Standings pagination' })).toBeNull()
  expect(screen.getByText(new RegExp('^' + label + ' · Resets '))).toBeTruthy()
  for (const percent of ['100%', '85%', '70%']) expect(screen.getByText(percent, { exact: true })).toBeTruthy()
  if (attemptsRemaining) expect(screen.getByText(`Next attempt: ${[70, 85, 100][attemptsRemaining - 1]}% completion score`)).toBeTruthy()
  else expect(screen.getByRole('button', { name: /Practice today/ })).toBeTruthy()
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Start ranked run' }).disabled).toBe(attemptsRemaining === 0)
  await userEvent.setup().click(screen.getByRole('button', { name: 'Previous day' }))
  await screen.findByText('Day of 2026-12-14 UTC')
})


test('locks a solved day, displays the solve attempt and launches unranked practice', async () => {
  const gameId = '10000000-0000-0000-0000-000000000003'
  server.use(
    http.get('*/api/modes', () => HttpResponse.json({
      ...modes, dailySolo: { enabled: true, released: true, playable: true },
    })),
    http.get('*/api/solo/daily/', () => HttpResponse.json({
      week: '2026-12-15T00:00:00Z', currentWeek: '2026-12-15T00:00:00Z', resetAt: '2026-12-16T00:00:00Z',
      activeGameId: null, attemptsRemaining: 0, solved: true,
      standings: [{ rank: 1, score: 1785, displayName: 'You', isYou: true, inPage: true, solveAttempt: 2 }],
    })),
    http.post('*/api/solo/daily/practice', () => HttpResponse.json({ gameId, isDaily: true })),
    http.get('*/api/solo/daily/' + gameId, () => HttpResponse.json({ ...initialGame, id: gameId, dailyPractice: true })),
  )
  window.history.replaceState(null, '', '#daily')
  renderArea()
  await screen.findByText('Daily puzzle solved. Your ranked result is locked.')
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Start ranked run' }).disabled).toBe(true)
  expect(screen.getByRole('columnheader', { name: 'Solved on attempt' })).toBeTruthy()
  expect(within(screen.getByRole('row', { name: /You/ })).getByRole('cell', { name: /^2$/ })).toBeTruthy()
  await userEvent.setup().click(screen.getByRole('button', { name: /Practice today/ }))
  await screen.findByText('Unranked practice')
})
