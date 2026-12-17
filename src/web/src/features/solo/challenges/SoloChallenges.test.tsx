import { http, HttpResponse } from 'msw'
import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, test } from 'vitest'
import { renderArea, setupPlayerAreaTest } from '@/test/playerAreaTest'
import { initialGame } from '../solo.fixture'

const server = setupPlayerAreaTest()
const base = '*/api/solo/challenges'
const today = {
  name: 'Foundation Builder',
  rule: 'Build the foundations to a combined 20 cards.',
  resetsAt: '2026-12-18T00:00:00Z',
  drawCount: 1,
  activeGameId: null,
  cleared: false,
}
const id = '51c31cb1-d6c2-4f13-9131-e4df2370c74b'

test('starts from home, shows progress, and announces a newly earned challenge badge', async () => {
  let cleared = false
  const game = {
    ...initialGame, id,
    challenge: { name: today.name, rule: today.rule, progress: 19, goal: 20, allowRecycle: true },
  }
  server.use(
    http.get(base, () => HttpResponse.json({ ...today, cleared })),
    http.post(base, () => HttpResponse.json({ gameId: id })),
    http.get(base + '/' + id, () => HttpResponse.json(game)),
    http.post(base + '/' + id + '/actions', () => {
      cleared = true
      return HttpResponse.json({
        ...game, version: 1, outcome: 'won',
        challenge: { ...game.challenge, progress: 20 },
      })
    }),
    http.get('*/api/profile/achievements', () => HttpResponse.json(cleared ? [
      { id: 'first-challenge', name: 'First Challenge', earnedGameId: id },
    ] : [])),
  )
  renderArea()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('link', { name: 'Today’s challenge' }))
  await user.click(await screen.findByRole('button', { name: 'Start challenge' }))
  expect(await screen.findByText('19 / 20')).toBeTruthy()
  await user.click(screen.getByRole('button', { name: 'Draw from stock' }))
  expect(await screen.findByText('Challenge cleared.')).toBeTruthy()
  expect(screen.getByText('20 / 20')).toBeTruthy()
  expect(await screen.findByText(/First Challenge/)).toBeTruthy()
  await user.click(screen.getByRole('link', { name: 'Solo Challenges' }))
  expect(await screen.findByRole('button', { name: 'Play again' })).toBeTruthy()
})

test('retries the overview and resumes One Pass without a recycle action', async () => {
  let available = false
  server.use(
    http.get(base, () => available
      ? HttpResponse.json({ ...today, name: 'One Pass', activeGameId: id })
      : new HttpResponse(null, { status: 503 })),
    http.get(base + '/' + id, () => HttpResponse.json({
      ...initialGame, id, stockCount: 0,
      challenge: { name: 'One Pass', rule: 'Clear the deal without recycling the waste.', progress: 12, goal: 52, allowRecycle: false },
    })),
  )
  window.history.replaceState(null, '', '#challenges')
  renderArea()
  const user = userEvent.setup()
  const retry = await screen.findByRole('button', { name: 'Retry' })
  available = true
  await user.click(retry)
  await user.click(await screen.findByRole('link', { name: 'Resume challenge' }))
  const board = within(await screen.findByRole('group', { name: 'Klondike board' }))
  expect(board.getByRole<HTMLButtonElement>('button', { name: 'Stock empty' }).disabled).toBe(true)
  expect(board.queryByRole('button', { name: 'Recycle waste' })).toBeNull()
})

test('reports when a challenge cannot start', async () => {
  server.use(
    http.get(base, () => HttpResponse.json(today)),
    http.post(base, () => new HttpResponse(null, { status: 503 })),
  )
  window.history.replaceState(null, '', '#challenges')
  renderArea()
  await userEvent.setup().click(await screen.findByRole('button', { name: 'Start challenge' }))
  expect((await screen.findByRole('alert')).textContent).toContain('Could not start')
})
