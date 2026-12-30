import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { expect, test } from 'vitest'
import { renderArea, setupPlayerAreaTest } from '@/test/playerAreaTest'

const server = setupPlayerAreaTest()
const account = { id: 'admin-1', username: 'operator' }
const user = { id: 'player-2', username: 'cardplayer', emailConfirmed: true }

test('opens the directory from the account menu, searches, pages, and opens account details', async () => {
  server.use(
    http.get('*/api/admin/access', () => HttpResponse.json({ permissions: ['admin.console', 'admin.users.read'] })),
    http.get('*/api/admin/users/', ({ request }) => {
      const params = new URL(request.url).searchParams
      const empty = params.get('page') === '2' || params.get('search') === 'missing'
      return HttpResponse.json({ users: empty ? [] : [user], hasNext: !empty })
    }),
    http.get('*/api/admin/users/player-2', () => HttpResponse.json({
      ...user, email: 'cardplayer@example.test', providers: ['Google'],
    })),
  )
  renderArea(account)
  const person = userEvent.setup()
  await person.click(screen.getByRole('button', { name: 'Account menu' }))
  await person.click(await screen.findByRole('menuitem', { name: 'Admin users' }))
  expect(await screen.findByRole('heading', { name: 'User directory' })).toBeTruthy()
  await person.click(await screen.findByRole('button', { name: 'Next page' }))
  expect(await screen.findByText('No users found.')).toBeTruthy()
  await person.click(screen.getByRole('button', { name: 'Previous page' }))
  await screen.findByRole('link', { name: 'cardplayer' })

  const search = screen.getByRole('searchbox', { name: 'Username prefix or exact email' })
  await person.type(search, 'missing')
  await person.click(screen.getByRole('button', { name: 'Search' }))
  await screen.findByText('No users found.')
  await person.clear(search)
  await person.type(search, 'card')
  await person.click(screen.getByRole('button', { name: 'Search' }))
  await person.click(await screen.findByRole('link', { name: 'cardplayer' }))
  await screen.findByText('cardplayer@example.test')
  expect(await screen.findByText('Google')).toBeTruthy()
  expect(screen.queryByRole('button', { name: /suspend|delete|grant/i })).toBeNull()
  await person.click(screen.getByRole('link', { name: 'Back to users' }))
  await screen.findByRole('heading', { name: 'User directory' })
})

test('denies a player entering the directory directly and omits admin navigation', async () => {
  let checked = false
  server.use(
    http.get('*/api/admin/access', () => {
      checked = true
      return new HttpResponse(null, { status: 403 })
    }),
    http.get('*/api/admin/users/', () => new HttpResponse(null, { status: 403 })),
  )
  window.location.hash = '#/admin/users'
  renderArea({ id: 'player-1', username: 'player' })
  expect((await screen.findByRole('alert')).textContent).toMatch(/administrator access is required/i)
  await userEvent.setup().click(screen.getByRole('button', { name: 'Account menu' }))
  await waitFor(() => expect(checked).toBe(true))
  expect(screen.queryByRole('menuitem', { name: 'Admin users' })).toBeNull()
  expect(screen.queryByRole('table')).toBeNull()
})

test('denies a stale admin session when opening a bookmarked account', async () => {
  server.use(http.get('*/api/admin/users/player-2', () => new HttpResponse(null, { status: 403 })))
  window.location.hash = '#/admin/users/player-2'
  renderArea(account)
  expect((await screen.findByRole('alert')).textContent).toMatch(/administrator access is required/i)
  expect(screen.queryByRole('region', { name: 'Account information' })).toBeNull()
})

test('retries directory errors and reports a missing account', async () => {
  let attempts = 0
  server.use(
    http.get('*/api/admin/users/', () => ++attempts === 1
      ? new HttpResponse(null, { status: 500 })
      : HttpResponse.json({ users: [user], hasNext: false })),
    http.get('*/api/admin/users/player-2', () => new HttpResponse(null, { status: 404 })),
  )
  window.location.hash = '#/admin/users'
  renderArea(account)
  const person = userEvent.setup()
  await person.click(await screen.findByRole('button', { name: 'Retry users' }))
  await person.click(await screen.findByRole('link', { name: 'cardplayer' }))
  await screen.findByText('User not found.')
})

test('retries detail errors and displays the available fields for an unconfirmed local account', async () => {
  let attempts = 0
  server.use(http.get('*/api/admin/users/player-2', () => ++attempts === 1
    ? new HttpResponse(null, { status: 500 })
    : HttpResponse.json({ ...user, email: null, emailConfirmed: false, providers: [] })))
  window.location.hash = '#/admin/users/player-2'
  renderArea(account)
  await userEvent.setup().click(await screen.findByRole('button', { name: 'Retry user' }))
  await screen.findByText('No email assigned')
  expect(screen.getByText('None')).toBeTruthy()
})
