import { emptyProfile } from '../features/profile/stats/profile.fixture'
import { cleanup, render } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import { HashRouter } from 'react-router'
import { Provider } from 'react-redux'
import { afterAll, afterEach, beforeAll, vi } from 'vitest'
import { createAppStore } from '../app/store'
import type { Account } from '../features/accounts/session/sessionApi'
import { ApplicationLayout } from '../app/ApplicationLayout'
import { PlayerArea } from '../app/PlayerArea'

const planned = { enabled: false, released: false, playable: false }
export const modes = {
  solo: { enabled: true, released: true, playable: true },
  privateCoop: planned,
  sharedBoardCompetition: planned,
  sameDealRace: planned,
}

export function setupPlayerAreaTest() {
  const server = setupServer(
    http.get('*/api/admin/access', () => new HttpResponse(null, { status: 403 })),
  http.get('*/api/status', () => HttpResponse.json({ status: 'available' })),    http.get('*/api/race/bot/active', () => HttpResponse.json({ id: null })),
    http.get('*/api/profile/top-scores', () => HttpResponse.json([])),
    http.get('*/api/profile/placement-awards', () => HttpResponse.json([])),
    http.get('*/api/profile/achievements', () => HttpResponse.json([])),
    http.get('*/api/social/', () => HttpResponse.json({ friends: [], invitations: [], availableModes: [] })),
    http.post('*/api/social/presence', () => new HttpResponse(null, { status: 204 })),
    http.get('*/api/modes', () => HttpResponse.json(modes)),
    http.get('*/api/profile', () => HttpResponse.json(emptyProfile)),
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
    sessionStorage.clear()
    window.history.replaceState(null, '', window.location.pathname)
  })
  afterAll(() => {
    server.close()
    vi.unstubAllGlobals()
  })

  return server
}

export function renderArea(account?: Account) {
  return render(<Provider store={createAppStore()}><HashRouter><ApplicationLayout account={account}><PlayerArea accountId="player-1" /></ApplicationLayout></HashRouter></Provider>)
}

