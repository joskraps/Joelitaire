import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { delay, http, HttpResponse } from 'msw'
import { expect, test } from 'vitest'
import { modes, renderArea, setupPlayerAreaTest } from '@/test/playerAreaTest'
import { initialGame } from '../solo/solo.fixture'

const server = setupPlayerAreaTest()

test('opens Home with quick play and hides unavailable modes', async () => {
  renderArea()
  expect(screen.queryByRole('heading', { name: 'Your stats' })).toBeNull()
  expect(screen.queryByRole('region', { name: 'Ranked' })).toBeNull()
  expect(screen.queryByRole('region', { name: 'Play with friends' })).toBeNull()
  await screen.findByRole('link', { name: 'Today’s challenge' })
  expect(screen.getByRole('main').querySelector('a')?.textContent).toBe('Play Solitaire')
  await userEvent.setup().click(screen.getByRole('link', { name: 'Play Solitaire' }))
  await screen.findByRole('button', { name: 'Deal cards' })
})

test('returns Home and resumes the saved deal when solo is reopened', async () => {
  sessionStorage.setItem('joelitaire.solo.game.player-1', initialGame.id)
  server.use(http.get('*/api/solo/solo-test-deal', () => HttpResponse.json(initialGame)))
  window.history.replaceState(null, '', '#solo')
  const user = userEvent.setup()
  renderArea()

  await screen.findByRole('button', { name: 'Draw from stock' })
  await user.click(screen.getByRole('link', { name: 'Joelitaire home' }))
  await user.click(await screen.findByRole('link', { name: 'Continue playing' }))
  await screen.findByRole('button', { name: 'Draw from stock' })
})

test('keeps a disabled Solo mode unavailable on Home and on its direct route', async () => {
  server.use(http.get('*/api/modes', () => HttpResponse.json({
    ...modes,
    solo: { enabled: false, released: true, playable: false },
    privateCoop: { enabled: true, released: false, playable: false },
  })))
  const view = renderArea()
  await screen.findByText('Single Player is currently unavailable.')
  expect(screen.queryByRole('link', { name: 'Play Solitaire' })).toBeNull()
  expect(screen.queryByRole('link', { name: 'Open Private co-op' })).toBeNull()
  view.unmount()
  window.history.replaceState(null, '', '#solo')
  renderArea()
  await screen.findByText('Solo is currently unavailable.')
  expect(screen.queryByRole('button', { name: 'Deal cards' })).toBeNull()
})

test('opens fresh setup from Home even when an active game is saved', async () => {
  sessionStorage.setItem('joelitaire.solo.game.player-1', initialGame.id)
  const fresh = { ...initialGame, id: 'new-deal', drawCount: 3 }
  server.use(
    http.get('*/api/solo/solo-test-deal', () => HttpResponse.json({ ...initialGame, score: 85 })),
    http.post('*/api/solo/', async ({ request }) => {
      expect(await request.json()).toEqual({ drawCount: 3, timerMinutes: null })
      return HttpResponse.json(fresh, { status: 201 })
    }),
  )
  const user = userEvent.setup()
  renderArea()

  const resume = await screen.findByRole('link', { name: 'Continue playing' })
  expect(resume).toBe(resume.parentElement?.firstElementChild)
  await user.click(screen.getByRole('link', { name: 'New game' }))
  await screen.findByRole('heading', { name: 'Set up a deal' })
  expect(screen.queryByRole('button', { name: 'Draw from stock' })).toBeNull()
  expect(screen.queryByText('85')).toBeNull()
  expect(sessionStorage.getItem('joelitaire.solo.game.player-1')).toBe(initialGame.id)

  await user.click(screen.getByRole('radio', { name: 'Draw three' }))
  await user.click(screen.getByRole('button', { name: 'Deal cards' }))
  await screen.findByRole('button', { name: 'Draw from stock' })
  expect(screen.getByText('Single Player · Draw three')).toBeTruthy()
  expect(sessionStorage.getItem('joelitaire.solo.game.player-1')).toBe(fresh.id)
})

test('opens a race lobby only when the mode is playable', async () => {
  server.use(http.get('*/api/modes', () => HttpResponse.json({
    ...modes, sameDealRace: { enabled: true, released: true, playable: true },
  })))
  renderArea()
  await userEvent.setup().click(await screen.findByRole('link', { name: 'Open Player Exhibition' }))
  expect(await screen.findByRole('button', { name: 'Create race room' })).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Join race room' })).toBeTruthy()
})

test('groups playable games under Solo, Play with friends, and Ranked', async () => {
  const playable = { enabled: true, released: true, playable: true }
  server.use(http.get('*/api/modes', () => HttpResponse.json({
    ...modes, dailySolo: playable, weeklySolo: playable, rankedRace: playable, sameDealRace: playable,
  })))
  renderArea()

  const solo = within(await screen.findByRole('region', { name: 'Solo' }))
  const friends = within(screen.getByRole('region', { name: 'Play with friends' }))
  const ranked = within(screen.getByRole('region', { name: 'Ranked' }))
  expect(solo.getByRole('link', { name: 'Open Bot Exhibition' }).getAttribute('href')).toBe('#race/bot')
  expect(friends.getByRole('link', { name: 'Open Player Exhibition' }).getAttribute('href')).toBe('#race')
  expect(ranked.getByRole('link', { name: 'Open Daily Solo' }).getAttribute('href')).toBe('#daily')
  expect(ranked.getByText('Up to three ranked attempts on today’s shared deal.')).toBeTruthy()
  expect(ranked.getByRole('link', { name: 'Open Weekly Solo' }).getAttribute('href')).toBe('#weekly')
  expect(ranked.getByRole('link', { name: 'Open Ranked Race' }).getAttribute('href')).toBe('#ranked')
})

test('returns from setup to Home and restores its active navigation state', async () => {
  renderArea()
  expect(screen.getByRole('heading', { name: 'Choose a game', level: 1 })).toBeTruthy()
  expect(screen.getByRole('link', { name: 'Joelitaire home' }).getAttribute('aria-current')).toBe('page')
  const user = userEvent.setup()
  await user.click(await screen.findByRole('link', { name: 'Play Solitaire' }))
  await screen.findByRole('heading', { name: 'Single Player', level: 1 })
  expect(screen.getByRole('link', { name: 'Joelitaire home' }).getAttribute('aria-current')).toBeNull()
  await user.click(screen.getByRole('link', { name: /Back to Home/ }))
  await screen.findByRole('heading', { name: 'Choose a game', level: 1 })
})

test('shows the availability loading state and lets the player retry after a failure', async () => {
  let attempts = 0
  server.use(http.get('*/api/modes', async () => {
    if (++attempts === 1) {
      await delay(50)
      return new HttpResponse(null, { status: 500 })
    }
    return HttpResponse.json(modes)
  }))
  renderArea()
  expect(screen.getByText('Checking game availability…')).toBeTruthy()
  await screen.findByText('Could not check game availability.')
  await userEvent.setup().click(screen.getByRole('button', { name: 'Retry modes' }))
  await screen.findByRole('link', { name: 'Play Solitaire' })
  expect(screen.queryByText('Could not check game availability.')).toBeNull()
})
