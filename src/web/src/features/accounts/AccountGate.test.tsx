import { emptyProfile } from '../profile/stats/profile.fixture'
import { act, cleanup, render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import { HashRouter } from 'react-router'
import { Provider } from 'react-redux'
import { afterAll, afterEach, beforeAll, expect, test, vi } from 'vitest'
import { api } from '../../app/api'
import { createAppStore } from '../../app/store'
import { AccountGate } from './AccountGate'
import { rememberSignInDestination } from './session/returnTo'
import { PlayerArea } from '../../app/PlayerArea'

const account = { id: 'player-1', username: 'player-one' }
const server = setupServer(
  http.get('*/api/admin/access', () => new HttpResponse(null, { status: 403 })),
  http.get('*/api/status', () => HttpResponse.json({ status: 'available' })),  http.get('*/api/account/session', () => new HttpResponse(null, { status: 401 })),
  http.get('*/api/account/providers', () => HttpResponse.json({ google: false })),
  http.get('*/api/profile/achievements', () => HttpResponse.json([])),
  http.get('*/api/profile/placement-awards', () => HttpResponse.json([])),
  http.get('*/api/social/', () => HttpResponse.json({ friends: [], invitations: [], availableModes: [] })),
  http.post('*/api/social/presence', () => new HttpResponse(null, { status: 204 })),
)

beforeAll(() => {
  const NodeRequest = globalThis.Request
  vi.stubGlobal('Request', class extends NodeRequest {
    constructor(input: RequestInfo | URL, init?: RequestInit) {
      super(typeof input === 'string' ? new URL(input, window.location.href) : input, init)
    }
  })
  server.listen({ onUnhandledRequest: 'error' })
})
afterEach(() => {
  cleanup()
  server.resetHandlers()
  sessionStorage.removeItem('joelitaire.sign-in-return')
  window.history.replaceState(null, '', window.location.pathname)
})
afterAll(() => {
  server.close()
  vi.unstubAllGlobals()
})

function view() {
  render(<Provider store={createAppStore()}>
    <HashRouter><AccountGate>{(id) => <p>Game for {id}</p>}</AccountGate></HashRouter>
  </Provider>)
}

test('switches the signed-out page to light mode and restores it after remounting', async () => {
  const key = 'joelitaire.color-scheme'
  window.localStorage.removeItem(key)
  try {
    view()
    const toggle = await screen.findByRole('switch', { name: 'Light mode' })
    expect(toggle.getAttribute('aria-checked')).toBe('false')
    expect(document.documentElement.dataset.colorScheme).toBe('dark')
    toggle.focus()
    await userEvent.setup().keyboard(' ')
    expect(toggle.getAttribute('aria-checked')).toBe('true')
    expect(document.documentElement.dataset.colorScheme).toBe('light')
    cleanup()
    view()
    const reopened = await screen.findByRole('switch', { name: 'Light mode', checked: true })
    expect(document.documentElement.dataset.colorScheme).toBe('light')
    await userEvent.setup().click(reopened)
    expect(document.documentElement.dataset.colorScheme).toBe('dark')
    expect(window.localStorage.getItem(key)).toBe('dark')
  } finally {
    window.localStorage.removeItem(key)
  }
})

async function fillCredentials(user: ReturnType<typeof userEvent.setup>) {
  await user.type(await screen.findByLabelText('Username'), account.username)
  await user.type(screen.getByLabelText('Password'), 'test-password-123')
}

test('registers a player and opens the game', async () => {
  server.use(http.post('*/api/account/register', async ({ request }) => {
    expect(request.headers.get('X-Joelitaire-Request')).toBe('1')
    expect(await request.json()).toEqual({ username: account.username, password: 'test-password-123' })
    return HttpResponse.json(account)
  }))
  const user = userEvent.setup()
  view()
  await user.click(await screen.findByRole('button', { name: 'Create account' }))
  await fillCredentials(user)
  await user.click(screen.getByRole('button', { name: 'Register' }))

  await screen.findByText('Game for player-1')
})

test('shows an account registration rate limit and permits retry', async () => {
  let attempts = 0
  server.use(http.post('*/api/account/register', () =>
    ++attempts === 1 ? new HttpResponse(null, { status: 429 }) : HttpResponse.json(account)))
  const user = userEvent.setup()
  view()
  await user.click(await screen.findByRole('button', { name: 'Create account' }))
  await fillCredentials(user)
  await user.click(screen.getByRole('button', { name: 'Register' }))
  await screen.findByText('Too many account attempts. Wait a moment and try again.')
  await user.click(screen.getByRole('button', { name: 'Register' }))
  await screen.findByText('Game for player-1')
})

test('shows a Google account registration rate limit', async () => {
  window.location.hash = '#google/complete'
  server.use(http.post('*/api/account/google/complete', async ({ request }) => {
    const input = await request.json() as { username?: string }
    return input.username ? new HttpResponse(null, { status: 429 }) : HttpResponse.json({ status: 'chooseUsername' })
  }))
  const user = userEvent.setup()
  view()
  await user.type(await screen.findByLabelText('Choose a Joelitaire username'), 'new-player')
  await user.click(screen.getByRole('button', { name: 'Create account' }))
  await screen.findByText('Too many account attempts. Wait a moment and try again.')
})

test('shows a generic invalid credentials message and allows retry', async () => {
  let attempts = 0
  server.use(http.post('*/api/account/login', () =>
    attempts++ === 0 ? new HttpResponse(null, { status: 401 }) : HttpResponse.json(account)))
  const user = userEvent.setup()
  const store = createAppStore()
  render(<Provider store={store}><HashRouter><AccountGate>{id => <p>Game for {id}</p>}</AccountGate></HashRouter></Provider>)
  await fillCredentials(user)
  let finishRefresh!: () => void
  const refreshed = new Promise<void>(resolve => { finishRefresh = resolve })
  server.use(http.get('*/api/account/session', async () => {
    await refreshed
    return new HttpResponse(null, { status: 401 })
  }))
  try {
    act(() => { store.dispatch(api.util.invalidateTags(['Session'])) })
    expect((screen.getByLabelText('Username') as HTMLInputElement).value).toBe(account.username)
  } finally {
    await act(async () => { finishRefresh() })
  }
  await user.click(screen.getByRole('button', { name: 'Sign in' }))

  await screen.findByText(/Username or password is incorrect/)
  expect(screen.queryByText('Game for player-1')).toBeNull()

  await user.click(screen.getByRole('button', { name: 'Sign in' }))
  await screen.findByText('Game for player-1')
})

test('restores an existing session and returns to sign-in after logout', async () => {
  server.use(
    http.get('*/api/status', () => HttpResponse.json({ status: 'available' })),    http.get('*/api/account/session', () => HttpResponse.json(account)),
    http.post('*/api/account/logout', () => new HttpResponse(null, { status: 204 })),
  )
  signedInHome()
  const user = userEvent.setup()
  const menu = await screen.findByRole('button', { name: 'Account menu' })
  await user.tab()
  expect(document.activeElement).toBe(screen.getByRole('link', { name: 'Joelitaire home' }))
  await screen.findByRole('link', { name: 'Friends notifications' })
  await user.tab()
  expect(document.activeElement).toBe(screen.getByRole('switch', { name: 'Light mode' }))
  await user.tab()
  expect(document.activeElement).toBe(screen.getByRole('link', { name: 'Friends notifications' }))
  await user.tab()
  expect(document.activeElement).toBe(menu)
  await user.keyboard('{Enter}')
  await user.click(await screen.findByRole('menuitem', { name: 'Sign out' }))

  await screen.findByRole('button', { name: 'Sign in' })
  expect(screen.queryByText('Game for player-1')).toBeNull()
})

test('can retry a failed session check', async () => {
  let checks = 0
  server.use(http.get('*/api/account/session', () =>
    checks++ === 0 ? new HttpResponse(null, { status: 503 }) : HttpResponse.json(account)))
  view()
  await userEvent.setup().click(await screen.findByRole('button', { name: 'Retry session' }))
  await screen.findByText('Game for player-1')
})

function signedInHome(session = () => HttpResponse.json(account)) {
  const mode = { enabled: true, released: true, playable: true }
  server.use(
    http.get('*/api/status', () => HttpResponse.json({ status: 'available' })),    http.get('*/api/account/session', session),
    http.get('*/api/modes', () => HttpResponse.json({
      solo: mode, rankedRace: mode, privateCoop: mode, sameDealRace: mode, sharedBoardCompetition: mode,
    })),
  )
  render(<Provider store={createAppStore()}>
    <HashRouter><AccountGate>{(id, signedIn) => <PlayerArea accountId={id} account={signedIn} />}</AccountGate></HashRouter>
  </Provider>)
}

test.each([
  ['Ranked Race', '#ranked', '*/api/race/ranked/queue'],
  ['Player Exhibition', '#race/10000000-0000-0000-0000-000000000001/play', '*/api/race/rooms/*/match'],
])('recovers the account screen after a %s request returns an expired session', async (_mode, route, endpoint) => {
  vi.stubGlobal('EventSource', class extends EventTarget { close() {} })
  let expired = false
  window.history.replaceState(null, '', route)
  server.use(
    http.get(endpoint, () => {
      expired = true
      return new HttpResponse(null, { status: 401 })
    }),
    http.get('*/api/race/ranked/standings', () => HttpResponse.json({ week: '2026-12-14', currentWeek: '2026-12-14', resetAt: '2026-12-21', standings: [] })),
  )
  try {
    signedInHome(() => expired ? new HttpResponse(null, { status: 401 }) : HttpResponse.json(account))
    await screen.findByRole('button', { name: 'Sign in' })
    expect(expired).toBe(true)
  } finally {
    cleanup()
    vi.stubGlobal('EventSource', undefined)
  }
})

test('opens display name settings from Home and updates the menu after saving', async () => {
  server.use(http.post('*/api/account/display-name', async ({ request }) => {
    expect(await request.json()).toEqual({ displayName: 'Joel' })
    return HttpResponse.json({ ...account, displayName: 'Joel' })
  }))
  signedInHome()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Account menu' }))
  expect(screen.getByText('player-one')).toBeTruthy()
  await user.click(screen.getByRole('menuitem', { name: 'Profile' }))
  await screen.findByRole('heading', { name: 'Profile' })
  expect(screen.getByRole('region', { name: 'Password' })).toBeTruthy()
  const displayName = within(screen.getByRole('region', { name: 'Display name' }))
  await user.type(displayName.getByRole('textbox', { name: 'Display name' }), ' Joel ')
  await user.click(screen.getByRole('button', { name: 'Save display name' }))
  await screen.findByText('Display name saved.')
  await user.click(screen.getByRole('link', { name: 'Joelitaire home' }))
  await user.click(await screen.findByRole('button', { name: 'Account menu' }))
  await screen.findByText('Joel')
})

test('selects an illustrated deck in Profile and keeps the preference when reopening settings', async () => {
  const key = 'joelitaire.deck-theme'
  window.localStorage.setItem(key, 'unavailable')
  try {
    signedInHome(() => HttpResponse.json({ ...account, supporterPack: true }))
    const user = userEvent.setup()
    await user.click(await screen.findByRole('button', { name: 'Account menu' }))
    await user.click(screen.getByRole('menuitem', { name: 'Profile' }))
    const picker = await screen.findByRole('button', { name: 'Deck theme Classic' })
    await user.click(picker)
    const items = within(screen.getByRole('menu', { name: 'Deck theme' })).getAllByRole('menuitemradio')
    expect(items).toHaveLength(31)
    const names = items.map(item => item.querySelector('span:not([aria-hidden])')?.textContent ?? '')
    expect(names).toEqual([...names].sort((a, b) => a.localeCompare(b, 'en')))
    const circuit = screen.getByRole('menuitemradio', { name: 'Circuit Sovereigns' })
    expect(circuit.querySelector('img')?.getAttribute('src')).toBe('/deck-themes/circuit-sovereigns-preview.jpg')
    await user.click(circuit)
    expect(screen.getByRole('img', { name: /Circuit Sovereigns deck concept/ }).getAttribute('src'))
      .toContain('circuit-sovereigns-preview.jpg')
    await user.click(screen.getByRole('link', { name: 'Joelitaire home' }))
    await user.click(await screen.findByRole('button', { name: 'Account menu' }))
    await user.click(screen.getByRole('menuitem', { name: 'Profile' }))
    const reopened = await screen.findByRole('button', { name: 'Deck theme Circuit Sovereigns' })
    await user.click(reopened)
    await user.click(screen.getByRole('menuitemradio', { name: 'Classic' }))
    expect(screen.queryByRole('img', { name: /deck concept/ })).toBeNull()
  } finally {
    window.localStorage.removeItem(key)
  }
})

test('previews supporter decks without applying them to a free account', async () => {
  const key = 'joelitaire.deck-theme'
  window.localStorage.setItem(key, 'signal-city')
  try {
    signedInHome()
    const user = userEvent.setup()
    await user.click(await screen.findByRole('button', { name: 'Account menu' }))
    await user.click(screen.getByRole('menuitem', { name: 'Profile' }))
    const picker = await screen.findByRole('button', { name: 'Deck theme Classic' })
    await user.click(picker)
    await user.click(screen.getByRole('menuitemradio', { name: /Pelagic Atlas.*Supporter pack/ }))
    expect(screen.getByText('This deck requires the supporter pack. Classic is active.')).toBeTruthy()
    expect(screen.getByRole('img', { name: /Pelagic Atlas deck concept/ }).getAttribute('src'))
      .toBe('/deck-themes/pelagic-atlas-preview.jpg')
    expect(window.localStorage.getItem(key)).toBe('signal-city')
  } finally {
    window.localStorage.removeItem(key)
  }
})

test('requires matching new passwords and clears the form after saving', async () => {
  let requests = 0
  server.use(http.post('*/api/account/password', async ({ request }) => {
    requests++
    expect(request.headers.get('X-Joelitaire-Request')).toBe('1')
    expect(await request.json()).toEqual({ currentPassword: 'old-test-password', newPassword: 'new-test-password' })
    return new HttpResponse(null, { status: 204 })
  }))
  signedInHome()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Account menu' }))
  await user.click(screen.getByRole('menuitem', { name: 'Profile' }))
  await screen.findByRole('heading', { name: 'Profile' })
  expect(screen.getByRole('region', { name: 'Display name' })).toBeTruthy()
  const current = await screen.findByLabelText<HTMLInputElement>('Current password')
  const password = screen.getByLabelText<HTMLInputElement>('New password', { exact: true })
  const confirm = screen.getByLabelText<HTMLInputElement>('Confirm new password')
  await user.type(current, 'old-test-password')
  await user.type(password, 'new-test-password')
  await user.type(confirm, 'mismatch-password')
  const submit = screen.getByRole('button', { name: 'Change password' })
  await user.click(submit)
  await screen.findByText('The new passwords do not match.')
  expect(requests).toBe(0)
  await user.clear(confirm)
  await user.type(confirm, 'new-test-password')
  await user.click(submit)
  await screen.findByText('Password changed.')
  expect(requests).toBe(1)
  expect([current.value, password.value, confirm.value]).toEqual(['', '', ''])
})
test('offers Google only when enabled and keeps password sign-in available', async () => {
  server.use(http.get('*/api/account/providers', () => HttpResponse.json({ google: true })))
  view()
  const panel = within(await screen.findByRole('region', { name: 'Sign in' }))
  const providers = within(panel.getByRole('group', { name: 'Other sign-in options' }))
  const google = await providers.findByRole('link', { name: 'Continue with Google' })
  expect(google.getAttribute('href')).toBe('/api/account/google/start')
  expect(panel.getByRole('button', { name: 'Sign in' })).toBeTruthy()
  expect(panel.getByRole('link', { name: 'Forgot password?' })).toBeTruthy()

  await userEvent.setup().click(panel.getByRole('button', { name: 'Create account' }))
  const registration = within(screen.getByRole('region', { name: 'Create an account' }))
  expect(registration.getByRole('button', { name: 'Register' })).toBeTruthy()
  expect(registration.getByLabelText('Password').getAttribute('aria-describedby')).toBe('sign-in-password-help')
  expect(registration.queryByRole('link', { name: 'Forgot password?' })).toBeNull()
  expect(registration.getByRole('link', { name: 'Continue with Google' })).toBeTruthy()
})

test('asks a first-time Google player for a username and opens their new session', async () => {
  let created = false
  server.use(
    http.get('*/api/status', () => HttpResponse.json({ status: 'available' })),    http.get('*/api/account/session', () => created
      ? HttpResponse.json({ ...account, hasPassword: false, googleLinked: true })
      : new HttpResponse(null, { status: 401 })),
    http.post('*/api/account/google/complete', async ({ request }) => {
      const input = await request.json()
      if (input && typeof input === 'object' && 'username' in input) {
        expect(input.username).toBe('player-one')
        created = true
        return HttpResponse.json({ status: 'signedIn' })
      }
      return HttpResponse.json({ status: 'chooseUsername' })
    }),
  )
  window.history.replaceState(null, '', '#google/complete')
  view()
  const user = userEvent.setup()
  await user.type(await screen.findByLabelText('Choose a Joelitaire username'), 'player-one')
  expect(screen.getByText(/If Google supplies a verified email/)).toBeTruthy()
  await user.click(screen.getByRole('button', { name: 'Create account' }))
  expect(await screen.findByText('Game for player-1')).toBeTruthy()
})

test('shows a cancellation message with a return to local sign-in', async () => {
  window.history.replaceState(null, '', '#google/error')
  view()
  expect(await screen.findByRole('alert')).toHaveProperty('textContent', 'Google sign-in was canceled or could not be completed.')
  await userEvent.setup().click(screen.getByRole('link', { name: 'Return to Joelitaire' }))
  expect(await screen.findByRole('button', { name: 'Sign in' })).toBeTruthy()
})

test('offers explicit linking in Profile and returns to the same account after linking', async () => {
  window.history.replaceState(null, '', '#profile')
  signedInHome()
  let linked = false
  server.use(
    http.get('*/api/account/providers', () => HttpResponse.json({ google: true })),
    http.get('*/api/status', () => HttpResponse.json({ status: 'available' })),    http.get('*/api/account/session', () => HttpResponse.json({ ...account, googleLinked: linked })),
    http.post('*/api/account/google/complete', () => {
      linked = true
      return HttpResponse.json({ status: 'linked' })
    }),
  )
  const link = await screen.findByRole('link', { name: 'Link Google account' })
  expect(link.getAttribute('href')).toBe('/api/account/google/start?link=true')
  window.location.hash = '#google/complete'
  expect(await screen.findByText('Google account linked.')).toBeTruthy()
  expect(screen.getByText('Sign-in username: player-one')).toBeTruthy()
})
test('offers Amazon sign-in and registration only when configured', async () => {
  server.use(http.get('*/api/account/providers', () => HttpResponse.json({ google: false, amazon: true })))
  view()
  const user = userEvent.setup()
  expect((await screen.findByRole('link', { name: 'Continue with Amazon' })).getAttribute('href')).toBe('/api/account/amazon/start')
  expect(screen.queryByRole('link', { name: 'Continue with Google' })).toBeNull()
  await user.click(screen.getByRole('button', { name: 'Create account' }))
  expect(screen.getByRole('link', { name: 'Continue with Amazon' })).toBeTruthy()
})

test('uses the configured Amazon origin for sign-in', async () => {
  server.use(http.get('*/api/account/providers', () => HttpResponse.json({ google: false, amazon: false, amazonSignInUrl: 'https://joelitaire.test/api/account/amazon/start' })))
  view()
  expect((await screen.findByRole('link', { name: 'Continue with Amazon' })).getAttribute('href')).toBe('https://joelitaire.test/api/account/amazon/start')
})

test('creates an Amazon-only account and opens its required email setup', async () => {
  let created = false
  server.use(
    http.get('*/api/account/session', () => created ? HttpResponse.json({ ...account, hasPassword: false, amazonLinked: true, confirmationRequired: true }) : new HttpResponse(null, { status: 401 })),
    http.post('*/api/account/amazon/complete', async ({ request }) => {
      const input = await request.json() as { username?: string }
      if (!input.username) return HttpResponse.json({ status: 'chooseUsername' })
      expect(input.username).toBe('player-one')
      created = true
      return HttpResponse.json({ status: 'signedIn' })
    }),
  )
  window.history.replaceState(null, '', '#amazon/complete')
  view()
  const user = userEvent.setup()
  await user.type(await screen.findByLabelText('Choose a Joelitaire username'), 'player-one')
  expect(screen.getByRole('link', { name: 'Sign in to link Amazon' })).toBeTruthy()
  await user.click(screen.getByRole('button', { name: 'Create account' }))
  await screen.findByText('Confirm your email before playing or linking a sign-in provider.')
  expect(screen.getByText('You sign in with Amazon.')).toBeTruthy()
  expect(screen.getByText('Amazon account linked.')).toBeTruthy()
  expect(screen.queryByText('Game for player-1')).toBeNull()
})

test('links Amazon in Profile while retaining the existing Google link and player', async () => {
  let linked = false
  window.history.replaceState(null, '', '#profile')
  server.use(
    http.get('*/api/account/providers', () => HttpResponse.json({ google: true, amazon: true })),
    http.get('*/api/account/session', () => HttpResponse.json({ ...account, googleLinked: true, amazonLinked: linked })),
    http.post('*/api/account/amazon/complete', () => {
      linked = true
      return HttpResponse.json({ status: 'linked' })
    }),
  )
  signedInHome(() => HttpResponse.json({ ...account, googleLinked: true, amazonLinked: linked }))
  const link = await screen.findByRole('link', { name: 'Link Amazon account' })
  expect(link.getAttribute('href')).toBe('/api/account/amazon/start?link=true')
  expect(screen.getByText('Google account linked.')).toBeTruthy()
  window.location.hash = '#amazon/complete'
  expect(await screen.findByText('Amazon account linked.')).toBeTruthy()
  expect(screen.getByText('Google account linked.')).toBeTruthy()
  expect(screen.getByText('Sign-in username: player-one')).toBeTruthy()
  expect(screen.queryByRole('link', { name: 'Link Amazon account' })).toBeNull()
})

test.each([
  ['error', 'Amazon sign-in was canceled or could not be completed.'],
  ['reauth', 'Sign out and sign back in before linking Amazon.'],
])('shows helpful Amazon %s feedback', async (route, message) => {
  window.history.replaceState(null, '', `#amazon/${route}`)
  view()
  expect(await screen.findByText(message)).toBeTruthy()
  await userEvent.setup().click(screen.getByRole('link', { name: 'Return to Joelitaire' }))
  await screen.findByRole('button', { name: 'Sign in' })
})
test('offers Apple sign-in and registration only when configured', async () => {
  server.use(http.get('*/api/account/providers', () => HttpResponse.json({ google: false, apple: true })))
  view()
  const user = userEvent.setup()
  expect((await screen.findByRole('link', { name: 'Continue with Apple' })).getAttribute('href')).toBe('/api/account/apple/start')
  expect(screen.queryByRole('link', { name: 'Continue with Google' })).toBeNull()
  await user.click(screen.getByRole('button', { name: 'Create account' }))
  expect(screen.getByRole('link', { name: 'Continue with Apple' })).toBeTruthy()
})

test('uses the configured Apple origin for sign-in', async () => {
  server.use(http.get('*/api/account/providers', () => HttpResponse.json({ google: false, apple: false, appleSignInUrl: 'https://joelitaire.test/api/account/apple/start' })))
  view()
  expect((await screen.findByRole('link', { name: 'Continue with Apple' })).getAttribute('href')).toBe('https://joelitaire.test/api/account/apple/start')
})

test('creates an Apple-only account and opens its required email setup', async () => {
  let created = false
  server.use(
    http.get('*/api/account/session', () => created ? HttpResponse.json({ ...account, hasPassword: false, appleLinked: true, confirmationRequired: true }) : new HttpResponse(null, { status: 401 })),
    http.post('*/api/account/apple/complete', async ({ request }) => {
      const input = await request.json() as { username?: string }
      if (!input.username) return HttpResponse.json({ status: 'chooseUsername' })
      expect(input.username).toBe('player-one')
      created = true
      return HttpResponse.json({ status: 'signedIn' })
    }),
  )
  window.history.replaceState(null, '', '#apple/complete')
  view()
  const user = userEvent.setup()
  await user.type(await screen.findByLabelText('Choose a Joelitaire username'), 'player-one')
  expect(screen.getByRole('link', { name: 'Sign in to link Apple' })).toBeTruthy()
  await user.click(screen.getByRole('button', { name: 'Create account' }))
  await screen.findByText('Confirm your email before playing or linking a sign-in provider.')
  expect(screen.getByText('You sign in with Apple.')).toBeTruthy()
  expect(screen.getByText('Apple account linked.')).toBeTruthy()
  expect(screen.queryByText('Game for player-1')).toBeNull()
  await user.click(screen.getByRole('button', { name: 'Delete account' }))
  expect(screen.getByText(/remove Joelitaire from your Apple Account settings/)).toBeTruthy()
})

test('links Apple in Profile while retaining the existing Google link and player', async () => {
  let linked = false
  window.history.replaceState(null, '', '#profile')
  server.use(
    http.get('*/api/account/providers', () => HttpResponse.json({ google: true, amazon: true, apple: true })),
    http.get('*/api/account/session', () => HttpResponse.json({ ...account, googleLinked: true, amazonLinked: true, appleLinked: linked })),
    http.post('*/api/account/apple/complete', () => {
      linked = true
      return HttpResponse.json({ status: 'linked' })
    }),
  )
  signedInHome(() => HttpResponse.json({ ...account, googleLinked: true, amazonLinked: true, appleLinked: linked }))
  const link = await screen.findByRole('link', { name: 'Link Apple account' })
  expect(link.getAttribute('href')).toBe('/api/account/apple/start?link=true')
  expect(screen.getByText('Google account linked.')).toBeTruthy()
  expect(screen.getByText('Amazon account linked.')).toBeTruthy()
  window.location.hash = '#apple/complete'
  expect(await screen.findByText('Apple account linked.')).toBeTruthy()
  expect(screen.getByText('Google account linked.')).toBeTruthy()
  expect(screen.getByText('Amazon account linked.')).toBeTruthy()
  expect(screen.getByText('Sign-in username: player-one')).toBeTruthy()
  expect(screen.queryByRole('link', { name: 'Link Apple account' })).toBeNull()
})

test.each([
  ['error', 'Apple sign-in was canceled or could not be completed.'],
  ['reauth', 'Sign out and sign back in before linking Apple.'],
])('shows helpful Apple %s feedback', async (route, message) => {
  window.history.replaceState(null, '', `#apple/${route}`)
  view()
  expect(await screen.findByText(message)).toBeTruthy()
  await userEvent.setup().click(screen.getByRole('link', { name: 'Return to Joelitaire' }))
  await screen.findByRole('button', { name: 'Sign in' })
})
test('lets an unconfirmed player save an email but keeps gameplay inaccessible', async () => {
  server.use(
    http.get('*/api/status', () => HttpResponse.json({ status: 'available' })),    http.get('*/api/account/session', () => HttpResponse.json({ ...account, confirmationRequired: true })),
    http.post('*/api/account/email/', async ({ request }) => {
      expect(await request.json()).toEqual({ email: 'player@example.test' })
      return HttpResponse.json({
        account: { ...account, email: 'player@example.test', confirmationRequired: true, emailConfirmed: false },
        sent: true,
      })
    }),
    http.post('*/api/account/email/resend', () => new HttpResponse(null, { status: 204 })),
  )
  window.history.replaceState(null, '', '#solo')
  view()
  const user = userEvent.setup()
  await screen.findByText('Confirm your email before playing or linking a sign-in provider.')
  expect(screen.queryByText('Game for player-1')).toBeNull()
  expect(screen.queryByRole('navigation', { name: 'Account pages' })).toBeNull()
  await user.type(await screen.findByLabelText('Email address'), 'player@example.test')
  await user.click(screen.getByRole('button', { name: 'Save email' }))
  await screen.findByText('Email saved. Check your inbox for a confirmation link.')
  expect(await screen.findByText('Email unconfirmed')).toBeTruthy()
  expect(screen.getByRole<HTMLInputElement>('textbox', { name: 'Email address' }).readOnly).toBe(true)
  expect(screen.queryByRole('button', { name: 'Save email' })).toBeNull()
  await user.click(screen.getByRole('button', { name: 'Resend confirmation' }))
  await screen.findByText('Confirmation email sent.')
})

test('confirms the email link and refreshes the account before opening Profile', async () => {
  let confirmed = false
  server.use(
    http.get('*/api/status', () => HttpResponse.json({ status: 'available' })),    http.get('*/api/account/session', () => HttpResponse.json({
      ...account, email: 'player@example.test', confirmationRequired: true, emailConfirmed: confirmed,
    })),
    http.post('*/api/account/email/confirm', async ({ request }) => {
      expect(request.headers.get('X-Joelitaire-Request')).toBe('1')
      expect(await request.json()).toEqual({ user: 'player-1', token: 'fake-token+' })
      confirmed = true
      return new HttpResponse(null, { status: 204 })
    }),
  )
  window.history.replaceState(null, '', '#confirm-email?user=player-1&token=fake-token%2B')
  view()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Confirm email address' }))
  await screen.findByText('Email confirmed.')
  await user.click(screen.getByRole('link', { name: 'Continue to Joelitaire' }))
  await screen.findByText('Game for player-1')
})

test('shows Google on registration at an alternate app URL and uses the registered origin', async () => {
  server.use(http.get('*/api/account/providers', () => HttpResponse.json({
    google: false,
    googleSignInUrl: 'https://localhost:5174/api/account/google/start',
  })))
  view()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Create account' }))
  await screen.findByRole('heading', { name: 'Create an account' })
  const google = await screen.findByRole('link', { name: 'Continue with Google' })
  expect(google.getAttribute('href')).toBe('https://localhost:5174/api/account/google/start')
})

test('links a confirmed-email match to the existing account instead of offering registration', async () => {
  let linked = false
  let attempt = 0
  server.use(
    http.get('*/api/status', () => HttpResponse.json({ status: 'available' })),    http.get('*/api/account/session', () => linked
      ? HttpResponse.json({ ...account, googleLinked: true })
      : new HttpResponse(null, { status: 401 })),
    http.post('*/api/account/google/complete', () => HttpResponse.json({ status: 'linkExisting' })),
    http.post('*/api/account/google/link-existing', async ({ request }) => {
      expect(request.headers.get('X-Joelitaire-Request')).toBe('1')
      const credentials = await request.json()
      if (attempt++ === 0) return HttpResponse.json('Check your Joelitaire password.', { status: 400 })
      expect(credentials).toEqual({ username: 'player-one', password: 'test-password-123' })
      linked = true
      return HttpResponse.json({ status: 'signedIn' })
    }),
  )
  window.history.replaceState(null, '', '#google/complete')
  view()
  const user = userEvent.setup()
  const username = await screen.findByLabelText('Joelitaire username')
  expect(screen.queryByRole('button', { name: 'Create account' })).toBeNull()
  await user.type(username, 'player-one')
  const password = screen.getByLabelText('Joelitaire password')
  await user.type(password, 'wrong-password-123')
  await user.click(screen.getByRole('button', { name: 'Link existing account' }))
  await screen.findByText('Check your Joelitaire password.')
  await user.clear(password)
  await user.type(password, 'test-password-123')
  await user.click(screen.getByRole('button', { name: 'Link existing account' }))
  await screen.findByText('Game for player-1')
})

test('keeps the same app header and profile menu across Home, Bot Exhibition, and Profile', async () => {
  server.use(http.get('*/api/race/bot/active', () => HttpResponse.json({ id: null })))
  signedInHome()
  const user = userEvent.setup()
  const setup = await screen.findByRole('link', { name: 'Open Bot Exhibition' })
  const header = screen.getByRole('banner')
  await user.click(setup)
  await screen.findByRole('heading', { name: 'Bot Exhibition' })
  expect(screen.getByRole('banner')).toBe(header)
  const headerUi = within(header)
  await user.click(headerUi.getByRole('button', { name: 'Account menu' }))
  await user.click(screen.getByRole('menuitem', { name: 'Profile' }))
  await screen.findByRole('heading', { name: 'Profile' })
  const accountNav = within(screen.getByRole('navigation', { name: 'Account pages' }))
  expect(accountNav.getByRole('link', { name: 'Profile' }).getAttribute('aria-current')).toBe('page')
  expect(screen.getByRole('heading', { name: 'Account details', level: 2 })).toBeTruthy()
  expect(screen.getByRole('heading', { name: 'Sign-in and security', level: 2 })).toBeTruthy()
  expect(screen.getByRole('heading', { name: 'Delete account', level: 2 })).toBeTruthy()
  expect(screen.getByRole('banner')).toBe(header)
  await user.click(headerUi.getByRole('button', { name: 'Account menu' }))
  expect(screen.getByRole('menuitem', { name: 'Profile' }).getAttribute('aria-current')).toBe('page')
  await user.keyboard('{Escape}')
  await user.click(headerUi.getByRole('link', { name: 'Joelitaire home' }))
  await screen.findByRole('heading', { name: 'Choose a game' })
  expect(screen.getByRole('banner')).toBe(header)
})

test('opens Your stats from the account menu and loads results only on that page', async () => {
  let requests = 0
  server.use(http.get('*/api/profile', () => {
    requests++
    return HttpResponse.json(emptyProfile)
  }))
  signedInHome()
  const user = userEvent.setup()
  await screen.findByRole('heading', { name: 'Choose a game' })
  expect(screen.queryByRole('heading', { name: 'Your stats' })).toBeNull()
  expect(requests).toBe(0)

  await user.click(screen.getByRole('button', { name: 'Account menu' }))
  await user.click(screen.getByRole('menuitem', { name: 'Your stats' }))
  await screen.findByRole('heading', { name: 'Your stats', level: 1 })
  await screen.findByRole('article', { name: 'Single Player' })
  expect(requests).toBe(1)

  await user.click(screen.getByRole('link', { name: 'Joelitaire home' }))
  await screen.findByRole('heading', { name: 'Choose a game' })
  expect(screen.queryByRole('heading', { name: 'Your stats' })).toBeNull()
})

test('opens private achievements from the account menu and retries a failed load', async () => {
  let available = false
  server.use(http.get('*/api/profile/achievements', () => !available
    ? new HttpResponse(null, { status: 503 })
    : HttpResponse.json([
      { id: 'first-win', name: 'First Win', rule: 'Win one Single Player deal.',
        goal: 1, progress: 1, earnedGameId: 'old-win', earnedAt: null },
      { id: 'ten-wins', name: 'Ten Wins', rule: 'Win ten Single Player deals.',
        goal: 10, progress: 3, earnedGameId: null, earnedAt: null },
    ])))
  signedInHome()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Account menu' }))
  await user.click(screen.getByRole('menuitem', { name: 'Achievements' }))
  await screen.findByRole('heading', { name: 'Achievements', level: 1 })
  const retry = await screen.findByRole('button', { name: 'Retry achievements' })
  available = true
  await user.click(retry)

  const first = within(await screen.findByRole('article', { name: 'First Win' }))
  expect(first.getByText('Earned from history')).toBeTruthy()
  expect(screen.getByRole<HTMLProgressElement>('progressbar', { name: 'Achievements earned' }).value).toBe(1)
  expect(screen.getByRole('heading', { name: 'Badge collection', level: 2 })).toBeTruthy()
  const milestone = within(screen.getByRole('article', { name: 'Ten Wins' }))
  expect(milestone.getByText('3 / 10 · Locked')).toBeTruthy()
  expect(milestone.getByRole<HTMLProgressElement>('progressbar', { name: 'Ten Wins progress' }).value).toBe(3)
})

test('shows only earned badge artwork on the left side of the signed-in status bar', async () => {
  server.use(http.get('*/api/profile/achievements', () => HttpResponse.json([
    { id: 'first-win', name: 'First Win', goal: 1, progress: 1, earnedGameId: 'first', earnedAt: null },
    { id: 'triple-draw', name: 'Triple Draw', goal: 1, progress: 1, earnedGameId: 'third', earnedAt: null },
    { id: 'ten-wins', name: 'Ten Wins', goal: 10, progress: 3, earnedGameId: null, earnedAt: null },
  ])))
  signedInHome()
  const footer = within(screen.getByRole('contentinfo'))
  const badges = await footer.findByRole('link', { name: 'Earned achievements: First Win, Triple Draw' })
  const art = [...badges.querySelectorAll('svg')]
  expect(art).toHaveLength(2)
  expect(art[0].innerHTML).not.toBe(art[1].innerHTML)
  expect(badges.parentElement?.firstElementChild).toBe(badges)
  await userEvent.setup().click(badges)
  await screen.findByRole('heading', { name: 'Achievements', level: 1 })
})

test('previews earned badges and renders private medals after a retry', async () => {
  const earned = [
    ['daily-clear', 'Daily Clear'], ['weekly-clear', 'Weekly Clear'], ['bot-race-win', 'Bot Race Win'],
    ['player-race-clear', 'Player Race Clear'], ['ranked-race-win', 'Ranked Race Win'],
  ]
  let available = false
  server.use(
    http.get('*/api/profile/achievements', () => HttpResponse.json(earned.map(([id, name]) => ({
      id, name, goal: 1, progress: 1, earnedGameId: id, earnedAt: '2026-01-06T00:00:00Z',
    })))),
    http.get('*/api/profile/placement-awards', () => available ? HttpResponse.json([
      { mode: 'daily-solo', rank: 3, periodStart: '2026-01-06T00:00:00Z' },
      { mode: 'weekly-solo', rank: 2, periodStart: '2026-01-05T00:00:00Z' },
      { mode: 'ranked-race', rank: 1, periodStart: '2026-01-05T00:00:00Z' },
    ]) : new HttpResponse(null, { status: 503 })),
  )
  signedInHome()
  const footer = within(screen.getByRole('contentinfo'))
  const preview = await footer.findByRole('link', { name: /Earned achievements: Daily Clear.*1 more/ })
  expect(preview.querySelectorAll('svg')).toHaveLength(4)
  expect(within(preview).getByText('+1')).toBeTruthy()

  const user = userEvent.setup()
  await user.click(preview)
  const retry = await screen.findByRole('button', { name: 'Retry leaderboard awards' })
  expect(screen.getByRole('alert').textContent).toBe('Could not load leaderboard awards.')
  available = true
  await user.click(retry)
  const awards = within(screen.getByRole('region', { name: 'Leaderboard awards' }))
  expect((await awards.findAllByRole('heading', { level: 3 })).map(heading => heading.textContent)).toEqual([
    'Bronze · Daily Solo', 'Silver · Weekly Solo', 'Gold · Ranked Race',
  ])
  expect(awards.getByText(/^Day of .+ UTC$/)).toBeTruthy()
  expect(awards.getAllByText(/^Week of .+ UTC$/)).toHaveLength(2)

  const combined = footer.getByRole('link', { name: 'Earned achievements: Daily Clear, Weekly Clear, Bronze medal, Silver medal, 4 more' })
  expect(combined.querySelectorAll('svg')).toHaveLength(4)
  expect(within(combined).getByText('+4')).toBeTruthy()
})

test('shows an earned medal even when the player has no badges', async () => {
  server.use(http.get('*/api/profile/placement-awards', () => HttpResponse.json([
    { mode: 'ranked-race', rank: 1, periodStart: '2026-01-05T00:00:00Z' },
  ])))
  signedInHome()

  const footer = screen.getByRole('contentinfo')
  const medal = await within(footer).findByRole('link', { name: 'Earned achievements: Gold medal' })
  expect(footer.firstElementChild).toBe(medal)
  expect(medal.querySelectorAll('svg')).toHaveLength(1)
  await userEvent.setup().click(medal)
  await screen.findByRole('heading', { name: 'Gold · Ranked Race' })
})

test('shows a server round-trip measurement in the shared footer', async () => {
  view()
  const footer = screen.getByRole('contentinfo')
  expect(within(footer).getByText('Measuring…')).toBeTruthy()
  await within(footer).findByText(/^\d+ ms \((Good|Fair|Slow)\)$/)
})

test('reports a failed server latency measurement', async () => {
  server.use(http.get('*/api/status', () => new HttpResponse(null, { status: 503 })))
  view()
  const footer = within(screen.getByRole('contentinfo'))
  await footer.findByText('Unavailable')
  expect(footer.queryByRole('img')).toBeNull()
})

test('requests password recovery with the normal account header and a generic response', async () => {
  let requests = 0
  server.use(http.post('*/api/account/password-recovery/request', async ({ request }) => {
    expect(request.headers.get('X-Joelitaire-Request')).toBe('1')
    expect(await request.json()).toEqual({ username: account.username })
    requests++
    return new HttpResponse(null, { status: requests === 1 ? 429 : 204 })
  }))
  view()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('link', { name: 'Forgot password?' }))
  await screen.findByRole('heading', { name: 'Forgot password' })
  await user.type(screen.getByLabelText('Username'), account.username)
  await user.click(screen.getByRole('button', { name: 'Send reset link' }))
  await screen.findByText(/Too many attempts/)
  await user.click(screen.getByRole('button', { name: 'Send reset link' }))
  await screen.findByText(/If your account has a confirmed email/)
  await user.click(screen.getByRole('link', { name: 'Back to sign in' }))
  await screen.findByRole('heading', { name: 'Sign in' })
})

test('rejects a missing reset link and offers a new request', async () => {
  window.location.hash = '#reset-password?user=player-1'
  view()
  await screen.findByRole('alert')
  expect(screen.queryByLabelText('New password')).toBeNull()
  await userEvent.setup().click(screen.getByRole('link', { name: 'Request a new link' }))
  await screen.findByRole('heading', { name: 'Forgot password' })
})

test('returns to the original room invitation after a provider signs in', async () => {
  const destination = '/coop?invite=51c31cb1-d6c2-4f13-9131-e4df2370c74b'
  let signedIn = false
  server.use(
    http.get('*/api/account/session', () => signedIn ? HttpResponse.json(account) : new HttpResponse(null, { status: 401 })),
    http.post('*/api/account/google/complete', () => {
      signedIn = true
      return HttpResponse.json({ status: 'signedIn' })
    }),
  )
  rememberSignInDestination(destination)
  window.history.replaceState(null, '', '#google/complete')
  view()
  await screen.findByText('Game for player-1')
  expect(window.location.hash).toBe('#' + destination)
})

test('resets using the link token only after matching passwords and returns to sign in', async () => {
  window.location.hash = '#reset-password?user=player-1&token=example%2Btoken'
  let requests = 0
  server.use(http.post('*/api/account/password-recovery/reset', async ({ request }) => {
    expect(await request.json()).toEqual({ user: 'player-1', token: 'example+token', newPassword: 'new-password-123' })
    return new HttpResponse(null, { status: ++requests === 1 ? 400 : 204 })
  }))
  const user = userEvent.setup()
  view()
  await user.type(await screen.findByLabelText('New password', { exact: true }), 'new-password-123')
  const confirmation = screen.getByLabelText('Confirm new password')
  await user.type(confirmation, 'other-password-123')
  await user.click(screen.getByRole('button', { name: 'Reset password' }))
  await screen.findByText('The new passwords do not match.')
  expect(requests).toBe(0)
  await user.clear(confirmation)
  await user.type(confirmation, 'new-password-123')
  await user.click(screen.getByRole('button', { name: 'Reset password' }))
  await screen.findByText(/This link is invalid or expired/)
  await user.click(screen.getByRole('button', { name: 'Reset password' }))
  await screen.findByText('Password reset. Sign in with your new password.')
  await user.click(screen.getByRole('link', { name: 'Back to sign in' }))
  await screen.findByRole('heading', { name: 'Sign in' })
})

test.each([404, 503])('shows recovery request failure %s', async status => {
  server.use(http.post('*/api/account/password-recovery/request', () => new HttpResponse(null, { status })))
  window.location.hash = '#forgot-password'
  view()
  const user = userEvent.setup()
  await user.type(await screen.findByLabelText('Username'), account.username)
  await user.click(screen.getByRole('button', { name: 'Send reset link' }))
  await screen.findByText(status === 404 ? 'Password recovery is currently unavailable.' : 'Could not complete password recovery. Try again.')
})

test('allows retry when the password recovery network request fails', async () => {
  server.use(http.post('*/api/account/password-recovery/request', () => HttpResponse.error()))
  window.location.hash = '#forgot-password'
  view()
  const user = userEvent.setup()
  await user.type(await screen.findByLabelText('Username'), account.username)
  await user.click(screen.getByRole('button', { name: 'Send reset link' }))
  await screen.findByText('Could not complete password recovery. Try again.')
})

test('requires deletion confirmation, handles a rejected password, and clears the deleted account and game', async () => {
  let deleted = false
  let requests = 0
  sessionStorage.setItem('joelitaire.solo.game.player-1', 'saved-deal')
  server.use(http.post('*/api/account/delete', async ({ request }) => {
    expect(request.headers.get('X-Joelitaire-Request')).toBe('1')
    const input = await request.json()
    expect(input).toMatchObject({ confirmation: 'DELETE', password: 'test-password-123' })
    requests++
    if (requests === 1) return new HttpResponse(null, { status: 400 })
    deleted = true
    return new HttpResponse(null, { status: 204 })
  }))
  signedInHome(() => deleted ? new HttpResponse(null, { status: 401 }) : HttpResponse.json(account))
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Account menu' }))
  await user.click(screen.getByRole('menuitem', { name: 'Profile' }))
  const deleteButton = await screen.findByRole('button', { name: 'Delete account' })
  await user.click(deleteButton)
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Permanently delete account' }).disabled).toBe(true)
  await user.click(screen.getByRole('button', { name: 'Cancel' }))
  expect(requests).toBe(0)
  await user.click(screen.getByRole('button', { name: 'Delete account' }))
  await user.type(screen.getByLabelText('Password to delete account'), 'test-password-123')
  await user.type(screen.getByLabelText('Type DELETE to confirm'), 'DELETE')
  await user.click(screen.getByRole('button', { name: 'Permanently delete account' }))
  await screen.findByText('Check your current password and confirmation.')
  await user.click(screen.getByRole('button', { name: 'Permanently delete account' }))
  await screen.findByRole('heading', { name: 'Sign in' })
  expect(sessionStorage.getItem('joelitaire.solo.game.player-1')).toBeNull()
  expect(requests).toBe(2)
})

test('requires a recent sign-in for Google-only account deletion without requesting a password', async () => {
  server.use(http.post('*/api/account/delete', async ({ request }) => {
    expect(await request.json()).toEqual({ confirmation: 'DELETE' })
    return new HttpResponse(null, { status: 409 })
  }))
  signedInHome(() => HttpResponse.json({ ...account, hasPassword: false, googleLinked: true }))
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Account menu' }))
  await user.click(screen.getByRole('menuitem', { name: 'Profile' }))
  await user.click(await screen.findByRole('button', { name: 'Delete account' }))
  expect(screen.queryByLabelText('Password to delete account')).toBeNull()
  await user.type(screen.getByLabelText('Type DELETE to confirm'), 'DELETE')
  await user.click(screen.getByRole('button', { name: 'Permanently delete account' }))
  await screen.findByText('Sign out and sign back in before deleting your account.')
})

test('keeps the account and saved game available when deletion is unacknowledged or rate limited', async () => {
  sessionStorage.setItem('joelitaire.solo.game.player-1', 'saved-game')
  server.use(http.get('*/api/solo/saved-game', () => HttpResponse.json({ id: 'saved-game', outcome: 'inProgress' })))
  let attempt = 0
  server.use(http.post('*/api/account/delete', () => {
    attempt++
    if (attempt === 1) return HttpResponse.error()
    return new HttpResponse(null, { status: attempt === 2 ? 429 : 503 })
  }))
  signedInHome()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Account menu' }))
  await user.click(screen.getByRole('menuitem', { name: 'Profile' }))
  await user.click(await screen.findByRole('button', { name: 'Delete account' }))
  await user.type(screen.getByLabelText('Password to delete account'), 'test-password-123')
  await user.type(screen.getByLabelText('Type DELETE to confirm'), 'DELETE')
  await user.click(screen.getByRole('button', { name: 'Permanently delete account' }))
  await screen.findByText('Could not delete the account. Try again.')
  await user.click(screen.getByRole('button', { name: 'Permanently delete account' }))
  await screen.findByText('Too many attempts. Wait a moment and try again.')
  await user.click(screen.getByRole('button', { name: 'Permanently delete account' }))
  await screen.findByText('Could not delete the account. Try again.')
  expect(sessionStorage.getItem('joelitaire.solo.game.player-1')).toBe('saved-game')
  expect(screen.getByRole('heading', { name: 'Profile' })).toBeTruthy()
  expect(screen.getByRole('navigation', { name: 'Account pages' })).toBeTruthy()
  sessionStorage.removeItem('joelitaire.solo.game.player-1')
})

test('public support and privacy are available without signing in', async () => {
  server.use(http.get('*/api/account/support', () => HttpResponse.json({ email: 'support@example.test', operatorName: 'Example Operator' })))
  view()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('link', { name: 'Support' }))
  expect(await screen.findByRole('heading', { name: 'Support' })).toBeTruthy()
  expect((await screen.findByRole('link', { name: 'support@example.test' })).getAttribute('href')).toBe('mailto:support@example.test')
  await user.click(within(screen.getByRole('navigation', { name: 'Account information' })).getByRole('link', { name: 'Privacy' }))
  expect(await screen.findByRole('heading', { name: 'Privacy' })).toBeTruthy()
  expect(await screen.findByText('Service operator: Example Operator')).toBeTruthy()
  expect(screen.getByText(/linked Google, Amazon or Apple account identifiers/)).toBeTruthy()
})

test('privacy remains readable when contact information fails', async () => {
  window.location.hash = '#privacy'
  server.use(http.get('*/api/account/support', () => new HttpResponse(null, { status: 500 })))
  view()
  expect(await screen.findByRole('heading', { name: 'Privacy' })).toBeTruthy()
  expect((await screen.findByRole('alert')).textContent).toContain('Could not load contact information.')
})

test('restricted accounts can open support from the account menu when contact is unconfigured', async () => {
  server.use(
    http.get('*/api/account/session', () => HttpResponse.json({ ...account, confirmationRequired: true, emailConfirmed: false })),
    http.get('*/api/account/support', () => HttpResponse.json({ email: null, operatorName: null })),
  )
  view()
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'Account menu' }))
  await user.click(await screen.findByRole('menuitem', { name: 'Support' }))
  expect(await screen.findByRole('heading', { name: 'Support' })).toBeTruthy()
  expect(await screen.findByText('Support contact has not been configured.')).toBeTruthy()
})

test('keeps entered sign-in credentials when a known anonymous session is refreshed', async () => {
  const store = createAppStore()
  const user = userEvent.setup()
  render(<Provider store={store}><HashRouter><AccountGate>{id => <p>Game for {id}</p>}</AccountGate></HashRouter></Provider>)
  const username = await screen.findByLabelText('Username') as HTMLInputElement
  await user.type(username, account.username)
  let finishRefresh!: () => void
  const refreshed = new Promise<void>(resolve => { finishRefresh = resolve })
  server.use(http.get('*/api/account/session', async () => {
    await refreshed
    return new HttpResponse(null, { status: 401 })
  }))
  try {
    act(() => { store.dispatch(api.util.invalidateTags(['Session'])) })
    expect(screen.getByLabelText('Username')).toBe(username)
    expect(username.value).toBe(account.username)
  } finally {
    await act(async () => { finishRefresh() })
  }
})
