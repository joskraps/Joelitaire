import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { expect, test } from 'vitest'
import { renderArea, setupPlayerAreaTest } from '@/test/playerAreaTest'

const server = setupPlayerAreaTest()

test('shows Daily and Weekly Solo results with independent pagination', async () => {
  const completedAt = '2026-12-15T12:00:00Z'
  const result = { rankedPeriodStart: '2026-12-15T00:00:00Z', completedAt, timedOut: false }
  let dailyReads = 0
  server.use(
    http.get('*/api/profile/solo-history', () => HttpResponse.json({ games: [], hasMore: false })),
    http.get('*/api/profile/daily-solo', ({ request }) => {
      if (++dailyReads === 1) return new HttpResponse(null, { status: 503 })
      const page = new URL(request.url).searchParams.get('page')
      return page === '1'
        ? HttpResponse.json({ games: [
          { ...result, id: 'completed', outcome: 'won', score: 2410, dailyAttempt: 2 },
          { ...result, id: 'voided', outcome: 'void', score: null },
        ], hasMore: true })
        : HttpResponse.json({ games: [{ ...result, id: 'expired', outcome: 'lost', timedOut: true, score: 12 }], hasMore: false })
    }),
    http.get('*/api/profile/weekly-solo', () => HttpResponse.json({
      games: [{ ...result, id: 'conceded', outcome: 'lost', score: 42 }], hasMore: false,
    })),
  )
  window.history.replaceState(null, '', '#history')
  renderArea()
  const user = userEvent.setup()
  const view = await screen.findByRole('combobox', { name: 'View' })
  await user.selectOptions(view, 'daily-history')
  await user.click(await screen.findByRole('button', { name: 'Retry Daily Solo history' }))
  const daily = within(await screen.findByRole('table'))
  expect(daily.getByRole('columnheader', { name: 'Day (UTC)' })).toBeTruthy()
  expect(daily.getByRole('cell', { name: '2410' })).toBeTruthy()
  expect(daily.getByRole('columnheader', { name: 'Attempt' })).toBeTruthy()
  expect(daily.getByRole('cell', { name: /^2$/ })).toBeTruthy()
  expect(daily.getByRole('cell', { name: 'Void' })).toBeTruthy()
  expect(daily.getByRole('cell', { name: '—' })).toBeTruthy()
  await user.click(screen.getByRole('button', { name: 'Next page' }))
  await screen.findByRole('cell', { name: 'Timed out' })
  await user.click(screen.getByRole('button', { name: 'Previous page' }))
  await screen.findByRole('cell', { name: '2410' })
  await user.click(screen.getByRole('button', { name: 'Next page' }))
  await screen.findByRole('cell', { name: 'Timed out' })

  await user.selectOptions(view, 'weekly-history')
  expect(window.location.hash).toBe('#/history?view=weekly-history')
  const weekly = within(await screen.findByRole('table'))
  expect(weekly.getByRole('columnheader', { name: 'Week (UTC)' })).toBeTruthy()
  expect(weekly.getByRole('cell', { name: 'Conceded' })).toBeTruthy()
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Previous page' }).disabled).toBe(true)
})

test('retries Ranked Race history and can page back from its last page', async () => {
  let reads = 0
  server.use(
    http.get('*/api/profile/solo-history', () => HttpResponse.json({ games: [], hasMore: false })),
    http.get('*/api/profile/ranked-races', ({ request }) => {
      if (++reads === 1) return new HttpResponse(null, { status: 503 })
      const first = new URL(request.url).searchParams.get('page') === '1'
      const started = '2026-12-14T12:00:00Z'
      return HttpResponse.json({
        games: [{ id: first ? 'win' : 'void', startsAt: started, completedAt: started, result: first ? 'win' : 'void', score: first ? 2500 : null }],
        hasMore: first,
      })
    }),
  )
  window.history.replaceState(null, '', '#history')
  renderArea()
  const user = userEvent.setup()
  await user.selectOptions(await screen.findByRole('combobox', { name: 'View' }), 'ranked-history')
  await user.click(await screen.findByRole('button', { name: 'Retry ranked history' }))
  await screen.findByRole('cell', { name: '2500' })
  await user.click(screen.getByRole('button', { name: 'Next page' }))
  await screen.findByRole('cell', { name: 'void' })
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Next page' }).disabled).toBe(true)
  await user.click(screen.getByRole('button', { name: 'Previous page' }))
  await screen.findByRole('cell', { name: 'win' })
})


test('opens history and pages through dated and older results', async () => {
  server.use(http.get('*/api/profile/solo-history', ({ request }) => {
    const page = new URL(request.url).searchParams.get('page')
    return page === '1'
      ? HttpResponse.json({ games: [{ id: 'first', outcome: 'won', completedAt: '2026-12-01T12:00:00Z', drawCount: 3, score: 120, timedOut: false }], hasMore: true })
      : HttpResponse.json({ games: [{ id: 'second', outcome: 'lost', completedAt: null, drawCount: 1, score: null, timedOut: false }], hasMore: false })
  }))
  const user = userEvent.setup()
  renderArea()
  await user.click(screen.getByRole('link', { name: 'Game history' }))

  const table = await screen.findByRole('table')
  expect(within(table).getByText('Win')).toBeTruthy()
  expect(within(table).getByText('Three')).toBeTruthy()
  expect(within(table).getByText('120')).toBeTruthy()
  expect(table.querySelector('time')?.dateTime).toBe('2026-12-01T12:00:00Z')
  await user.click(screen.getByRole('button', { name: 'Next page' }))

  await screen.findByText('Date unavailable')
  expect(screen.getByText('Loss')).toBeTruthy()
  expect(within(screen.getByRole('table')).getByText('—')).toBeTruthy()
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Next page' }).disabled).toBe(true)
  await user.click(screen.getByRole('button', { name: 'Previous page' }))
  await screen.findByText('Win')
})

test('retries failed history and shows the empty state', async () => {
  let attempts = 0
  server.use(http.get('*/api/profile/solo-history', () => attempts++ === 0
    ? new HttpResponse(null, { status: 503 }) : HttpResponse.json({ games: [], hasMore: false })))
  window.history.replaceState(null, '', '#history')
  renderArea()
  await userEvent.setup().click(await screen.findByRole('button', { name: 'Retry history' }))
  await screen.findByText('You haven’t completed a solo game yet.')
})

test('shows bot results and fastest times grouped by race settings', async () => {
  const settings = { drawCount: 3, countdownMinutes: 10, difficulty: 'quick' }
  const finish = { id: 'saved', completedAt: '2026-12-08T13:00:00Z', playerMilliseconds: 12345 }
  server.use(
    http.get('*/api/profile/solo-history', () => HttpResponse.json({ games: [], hasMore: false })),
    http.get('*/api/profile/bot-races/', () => HttpResponse.json({ games: [{
      ...settings, ...finish, winner: 'player', decidedBy: 'completion', playerScore: 500, botScore: 50,
      botMilliseconds: 12345, playerStatus: 'completed', botStatus: 'opponentCompleted',
    }], hasMore: false })),
    http.get('*/api/profile/bot-races/fastest', () => HttpResponse.json([{ ...settings, times: [finish] }])),
  )
  window.history.replaceState(null, '', '#history')
  renderArea()
  const user = userEvent.setup()
  const view = await screen.findByRole('combobox', { name: 'View' })
  await user.selectOptions(view, 'bot-history')
  expect(screen.queryByRole('region', { name: 'Completed solo games' })).toBeNull()
  const table = await screen.findByRole('table', { name: 'Bot race history' })
  expect(within(table).getByText('Win · completion')).toBeTruthy()
  expect(within(table).getByText('50 pts · Opponent finished · 0:12.345')).toBeTruthy()
  await user.selectOptions(view, 'bot-fastest')
  expect(screen.queryByRole('table', { name: 'Bot race history' })).toBeNull()
  const group = await screen.findByText('Draw Three · 10 min countdown · Random · Quick', { selector: 'summary' })
  await user.click(group)
  expect(within(group.parentElement!).getByText(/^0:12.345/)).toBeTruthy()
})

test('shows Player Exhibition opponents, results, and verified-deal rankings', async () => {
  const setting = { drawCount: 3, countdownMinutes: null, guaranteedSolvable: true }
  const time = { id: 'player-result', completedAt: '2026-12-08T13:00:00Z', playerMilliseconds: 36910 }
  server.use(
    http.get('*/api/profile/solo-history', () => HttpResponse.json({ games: [], hasMore: false })),
    http.get('*/api/profile/player-races/', () => HttpResponse.json({ games: [{
      ...setting, ...time, opponent: 'Chris', winner: 'player', decidedBy: 'completion',
      playerScore: 500, opponentScore: 70, opponentMilliseconds: 36910,
      playerStatus: 'completed', opponentStatus: 'opponentCompleted',
    }], hasMore: false })),
    http.get('*/api/profile/player-races/fastest', () => HttpResponse.json([{ ...setting, times: [time] }])),
  )
  window.history.replaceState(null, '', '#history')
  renderArea()
  const user = userEvent.setup()
  const view = await screen.findByRole('combobox', { name: 'View' })
  await user.selectOptions(view, 'player-history')
  expect(screen.queryByRole('region', { name: 'Completed solo games' })).toBeNull()
  const table = await screen.findByRole('table', { name: 'Player race history' })
  expect(within(table).getByText(/^Chris/)).toBeTruthy()
  expect(within(table).getByText('Win · completion')).toBeTruthy()
  await user.selectOptions(view, 'player-fastest')
  expect(screen.queryByRole('table', { name: 'Player race history' })).toBeNull()
  const group = await screen.findByText('Draw Three · Elapsed Time · Guaranteed Solvable', { selector: 'summary' })
  await user.click(group)
  expect(within(group.parentElement!).getByText(/^0:36.910/)).toBeTruthy()
})
test('keeps history navigation available when a later page is empty', async () => {
  server.use(http.get('*/api/profile/solo-history', ({ request }) => {
    const page = new URL(request.url).searchParams.get('page')
    return HttpResponse.json(page === '1' ? {
      games: [{ id: 'first', outcome: 'won', completedAt: '2026-12-01T12:00:00Z', drawCount: 1, score: 120, timedOut: false }], hasMore: true,
    } : { games: [], hasMore: false })
  }))
  window.history.replaceState(null, '', '#history')
  renderArea()
  const user = userEvent.setup()
  await screen.findByRole('cell', { name: 'Win' })
  const navigation = within(screen.getByRole('navigation', { name: 'Account pages' }))
  expect(navigation.getByRole('link', { name: 'Game history' }).getAttribute('aria-current')).toBe('page')
  await user.click(screen.getByRole('button', { name: 'Next page' }))
  await screen.findByText('No results on this page.')
  const pagination = within(screen.getByRole('navigation', { name: 'History pagination' }))
  expect(pagination.getByText('Page 2')).toBeTruthy()
  expect(pagination.getByRole<HTMLButtonElement>('button', { name: 'Next page' }).disabled).toBe(true)
  await user.click(pagination.getByRole('button', { name: 'Previous page' }))
  await screen.findByRole('cell', { name: 'Win' })
})
