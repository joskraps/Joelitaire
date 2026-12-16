import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { expect, test } from 'vitest'
import { modes, renderArea, setupPlayerAreaTest } from '@/test/playerAreaTest'
import { initialGame } from '../solo/solo.fixture'

const server = setupPlayerAreaTest()

test('opens Home and offers solo and planned modes', async () => {
  renderArea()
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Create private room' }).disabled).toBe(true)
  expect(screen.getByText(/^Shared-board competition/)).toBeTruthy()
  expect(screen.getByText(/^Same-deal race/)).toBeTruthy()
  expect(screen.queryByRole('heading', { name: 'Your stats' })).toBeNull()
  expect(await screen.findAllByText('No ranked games are currently available.')).toHaveLength(2)
  await userEvent.setup().click(await screen.findByRole('link', { name: 'New game' }))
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
  await user.click(await screen.findByRole('link', { name: 'Resume deal' }))
  await screen.findByRole('button', { name: 'Draw from stock' })
})

test('keeps a disabled Solo mode unavailable on Home and on its direct route', async () => {
  server.use(http.get('*/api/modes', () => HttpResponse.json({
    ...modes,
    solo: { enabled: false, released: true, playable: false },
    privateCoop: { enabled: true, released: false, playable: false },
  })))
  const view = renderArea()
  await screen.findByText('Currently unavailable')
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'New game' }).disabled).toBe(true)
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Create private room' }).disabled).toBe(true)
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

  await screen.findByRole('link', { name: 'Resume deal' })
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
  await userEvent.setup().click(await screen.findByRole('link', { name: 'Player Exhibition lobby' }))
  expect(await screen.findByRole('button', { name: 'Create race room' })).toBeTruthy()
  expect(screen.getByRole('button', { name: 'Join race room' })).toBeTruthy()
})

test('groups playable games under Solo Casual, Multiplayer Exhibition, and their ranked groups', async () => {
  const playable = { enabled: true, released: true, playable: true }
  server.use(http.get('*/api/modes', () => HttpResponse.json({
    ...modes, dailySolo: playable, weeklySolo: playable, rankedRace: playable, sameDealRace: playable,
  })))
  renderArea()

  const solo = within(screen.getByRole('region', { name: 'Solo' }))
  const multiplayer = within(screen.getByRole('region', { name: 'Multiplayer' }))
  const soloCasual = within(solo.getByRole('region', { name: 'Casual' }))
  const soloRanked = within(solo.getByRole('region', { name: 'Ranked' }))
  const multiplayerExhibition = within(multiplayer.getByRole('region', { name: 'Exhibition' }))
  const multiplayerRanked = within(multiplayer.getByRole('region', { name: 'Ranked' }))

  expect((await soloCasual.findByRole('link', { name: 'New game' })).getAttribute('href')).toBe('#solo/new')
  expect(soloCasual.getByRole('link', { name: 'Bot Exhibition setup' }).getAttribute('href')).toBe('#race/bot')
  expect(soloRanked.getByRole('link', { name: 'Daily Solo ladder' }).getAttribute('href')).toBe('#daily')
  expect(soloRanked.getByRole('link', { name: 'Weekly Solo ladder' }).getAttribute('href')).toBe('#weekly')
  expect(multiplayerExhibition.getByRole('link', { name: 'Player Exhibition lobby' }).getAttribute('href')).toBe('#race')
  expect(multiplayerExhibition.getByRole<HTMLButtonElement>('button', { name: 'Create private room' }).disabled).toBe(true)
  expect(multiplayerRanked.getByRole('link', { name: 'Ranked Race ladder' }).getAttribute('href')).toBe('#ranked')
})
