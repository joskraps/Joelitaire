import { act, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { expect, test, vi } from 'vitest'
import { modes, renderArea, setupPlayerAreaTest } from '@/test/playerAreaTest'
import type { Social } from './socialApi'

const server = setupPlayerAreaTest()
const account = { id: 'player-1', username: 'my-name' }
const roomId = '51c31cb1-d6c2-4f13-9131-e4df2370c74b'

test('searches for friends, responds to requests, sends invitations and opens an accepted room', async () => {
  let stream: EventTarget | undefined
  vi.stubGlobal('EventSource', class extends EventTarget {
    constructor() { super(); stream = this }
    close() {}
  })
  const social: Social = {
    friends: [{ id: 'bob', username: 'Bob', status: 'incoming', online: false }],
    invitations: [], availableModes: ['coop', 'race', 'competition'],
  }
  server.use(
    http.get('*/api/social/', () => HttpResponse.json(social)),
    http.get('*/api/social/search', ({ request }) =>
      HttpResponse.json({ id: 'carol', username: new URL(request.url).searchParams.get('username') })),
    http.post('*/api/social/friends/carol/request', () => {
      social.friends.push({ id: 'carol', username: 'Carol', status: 'outgoing', online: false })
      return new HttpResponse(null, { status: 204 })
    }),
    http.post('*/api/social/friends/bob/accept', () => {
      social.friends[0] = { id: 'bob', username: 'Bob', status: 'friend', online: true }
      return new HttpResponse(null, { status: 204 })
    }),
    http.post('*/api/social/friends/bob/invite/competition', () => {
      social.invitations = [{ id: 'invite-1', friendId: 'bob', username: 'Bob', mode: 'competition',
        incoming: false, status: 'pending', roomId: null, expiresAt: '2026-12-18T00:00:00Z', senderSeen: false }]
      return HttpResponse.json({ id: 'invite-1' })
    }),
    http.delete('*/api/social/friends/carol', () => {
      social.friends = social.friends.filter(friend => friend.id !== 'carol')
      return new HttpResponse(null, { status: 204 })
    }),
    http.post('*/api/social/invitations/invite-1/open', () => HttpResponse.json({ mode: 'competition', roomId })),
    http.get('*/api/modes', () => HttpResponse.json({ ...modes, sharedBoardCompetition: { enabled: true, released: true, playable: true } })),
    http.get('*/api/competition/' + roomId, () => HttpResponse.json({
      id: roomId, status: 'lobby', isHost: true, guestJoined: true, hostReady: false, guestReady: false, version: 0,
    })),
  )
  renderArea(account)
  const user = userEvent.setup()
  await user.click(await screen.findByRole('link', { name: 'Friends, 1 notification' }))
  await user.click(await screen.findByRole('button', { name: 'Accept request' }))
  await within(screen.getByRole('region', { name: 'Friend requests' })).findByText('Friend request accepted.')
  const friend = within(await screen.findByRole('article', { name: 'Bob' }))
  expect(friend.getByText(/Online/)).toBeTruthy()
  await user.type(screen.getByLabelText('Username'), 'Carol')
  await user.click(screen.getByRole('button', { name: 'Find player' }))
  await user.click(await screen.findByRole('button', { name: 'Send friend request' }))
  await within(screen.getByRole('region', { name: 'Find a player' })).findByText('Friend request sent.')
  await user.click(await screen.findByRole('button', { name: 'Cancel request' }))
  await screen.findByText('Friend or request removed.')
  await user.selectOptions(friend.getByLabelText('Game'), 'competition')
  await user.click(friend.getByRole('button', { name: 'Invite to game' }))
  await screen.findByText('Waiting for response')
  social.invitations[0] = { ...social.invitations[0], status: 'accepted', roomId }
  act(() => stream?.dispatchEvent(new Event('social.changed')))
  await user.click(await screen.findByRole('button', { name: 'Open room' }))
  await screen.findByRole('heading', { name: 'Shared-board competition' })
  expect(await screen.findByText('Both players connected')).toBeTruthy()
})

test('accepts an incoming game invitation and shows a live notification', async () => {
  const social: Social = {
    friends: [{ id: 'bob', username: 'Bob', status: 'friend', online: false }],
    invitations: [{ id: 'incoming', username: 'Bob', friendId: 'bob', mode: 'coop', status: 'pending',
      incoming: true, roomId: null, expiresAt: '2026-12-18T00:00:00Z', senderSeen: false }],
    availableModes: ['coop'],
  }
  vi.stubGlobal('EventSource', class extends EventTarget { close() {} })
  server.use(
    http.get('*/api/social/', () => HttpResponse.json(social)),
    http.post('*/api/social/invitations/incoming/accept', () => {
      social.invitations[0] = { ...social.invitations[0], status: 'accepted', roomId }
      return HttpResponse.json({ mode: 'coop', roomId })
    }),
    http.get('*/api/modes', () => HttpResponse.json({ ...modes, privateCoop: { enabled: true, released: true, playable: true } })),
    http.get('*/api/coop/' + roomId, () => HttpResponse.json({ id: roomId, status: 'lobby', isHost: false,
      guestJoined: true, hostReady: false, guestReady: false, version: 0 })),
  )
  renderArea(account)
  const user = userEvent.setup()
  await user.click(await screen.findByRole('link', { name: 'Friends, 1 notification' }))
  await user.click(await screen.findByRole('button', { name: 'Accept invitation' }))
  await screen.findByRole('heading', { name: 'Private co-op' })
  await screen.findByText('Both players connected')
})

test('handles search and request failures and declines incoming invitations', async () => {
  const social: Social = { friends: [{ id: 'bob', username: 'Bob', status: 'incoming', online: false }],
    invitations: [{ id: 'invite', username: 'Bob', friendId: 'bob', mode: 'race', status: 'pending', incoming: true,
      roomId: null, expiresAt: '2026-12-18T00:00:00Z', senderSeen: false }], availableModes: [] }
  server.use(
    http.get('*/api/social/', () => HttpResponse.json(social)),
    http.get('*/api/social/search', () => new HttpResponse(null, { status: 404 })),
    http.post('*/api/social/friends/bob/accept', () => new HttpResponse(null, { status: 409 })),
    http.delete('*/api/social/invitations/invite', () => {
      social.invitations = []
      return new HttpResponse(null, { status: 204 })
    }),
    http.delete('*/api/social/friends/bob', () => {
      social.friends = []
      return new HttpResponse(null, { status: 204 })
    }),
  )
  window.history.replaceState(null, '', '#friends')
  renderArea(account)
  const user = userEvent.setup()
  await user.type(await screen.findByLabelText('Username'), 'missing')
  await user.click(screen.getByRole('button', { name: 'Find player' }))
  await screen.findByText('No player found with that username.')
  await user.click(screen.getByRole('button', { name: 'Accept request' }))
  await screen.findByText('Could not update the friendship. Please try again.')
  await user.click(screen.getByRole('button', { name: 'Decline invitation' }))
  await screen.findByText('Invitation dismissed.')
  await user.click(screen.getByRole('button', { name: 'Decline request' }))
  await screen.findByText('No pending friend requests.')
})

test('explains search, friend request and invitation throttling', async () => {
  let searches = 0
  server.use(
    http.get('*/api/social/', () => HttpResponse.json({
      friends: [{ id: 'bob', username: 'Bob', online: true, status: 'friend' }], invitations: [], availableModes: ['coop'],
    })),
    http.get('*/api/social/search', () => ++searches === 1 ? new HttpResponse(null, { status: 429 }) : HttpResponse.json({ id: 'carol', username: 'Carol' })),
    http.post('*/api/social/friends/carol/request', () => new HttpResponse(null, { status: 429 })),
    http.post('*/api/social/friends/bob/invite/coop', () => new HttpResponse(null, { status: 429 })),
  )
  window.history.replaceState(null, '', '#friends')
  renderArea(account)
  const user = userEvent.setup()
  await user.type(await screen.findByLabelText('Username'), 'Carol')
  await user.click(screen.getByRole('button', { name: 'Find player' }))
  await screen.findByText('Too many searches. Wait a moment and try again.')
  await user.click(screen.getByRole('button', { name: 'Find player' }))
  await user.click(await screen.findByRole('button', { name: 'Send friend request' }))
  await screen.findByText('Friend request limit reached. Wait or cancel a pending request before trying again.')
  await user.click(screen.getByRole('button', { name: 'Invite to game' }))
  await within(screen.getByRole('region', { name: 'Your friends' })).findByText('Invitation limit reached. Wait before sending another invitation.')
})
