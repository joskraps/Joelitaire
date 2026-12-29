import { AccountPage } from '@/app/AccountPage'
import { EmptyState, LoadingState, RetryState } from '@/components/ui/content-state'
import { StatusLabel } from '@/components/ui/status-label'
import { hasHttpStatus } from '@/app/request'
import { useState } from 'react'
import { useNavigate } from 'react-router'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { NativeSelect } from '@/components/ui/native-select'
import {
  modeNames, useGetSocialQuery, useLazySearchFriendQuery, useChangeFriendMutation,
  useSendInvitationMutation, useRespondInvitationMutation, useOpenInvitationMutation,
} from './socialApi'
import type { Friend, Mode } from './socialApi'

export function Friends({ accountId }: { accountId: string }) {
  const navigate = useNavigate()
  const { currentData: social, isError, refetch } = useGetSocialQuery(accountId, { refetchOnMountOrArgChange: true })
  const [username, setUsername] = useState('')
  const [found, setFound] = useState<{ id: string; username: string }>()
  const [feedback, setFeedback] = useState<{ text: string; error?: boolean; area: 'search' | 'requests' | 'invitations' | 'friends' }>()
  const [search, { isFetching: searching }] = useLazySearchFriendQuery()
  const [change, { isLoading: changing }] = useChangeFriendMutation()
  const [invite, { isLoading: inviting }] = useSendInvitationMutation()
  const [respond, { isLoading: responding }] = useRespondInvitationMutation()
  const [open, { isLoading: opening }] = useOpenInvitationMutation()

  async function find() {
    setFound(undefined)
    setFeedback(undefined)
    try { setFound(await search(username.trim()).unwrap()) }
    catch (error) { setFeedback({ area: 'search', text: hasHttpStatus(error, 429) ? 'Too many searches. Wait a moment and try again.' : 'No player found with that username.', error: true }) }
  }

  async function update(id: string, action: 'request' | 'accept' | 'remove') {
    const area = action === 'request' ? 'search' : social?.friends.some(friend => friend.id === id && friend.status === 'friend') ? 'friends' : 'requests'
    setFeedback(undefined)
    try {
      await change({ id, action }).unwrap()
      setFeedback({ area, text: action === 'request' ? 'Friend request sent.' : action === 'accept' ? 'Friend request accepted.' : 'Friend or request removed.' })
      if (action === 'request') setFound(undefined)
    } catch (error) { setFeedback({ area, text: hasHttpStatus(error, 429) ? 'Friend request limit reached. Wait or cancel a pending request before trying again.' : 'Could not update the friendship. Please try again.', error: true }) }
  }

  async function send(id: string, mode: Mode) {
    setFeedback(undefined)
    try {
      await invite({ id, mode }).unwrap()
      setFeedback({ area: 'friends', text: 'Game invitation sent.' })
    } catch (error) { setFeedback({ area: 'friends', text: hasHttpStatus(error, 429) ? 'Invitation limit reached. Wait before sending another invitation.' : 'Could not send the invitation. Check that the mode is available and no invitation is pending.', error: true }) }
  }

  async function reply(id: string, action: 'accept' | 'decline' | 'open') {
    setFeedback(undefined)
    try {
      const room = action === 'open' ? await open(id).unwrap() : await respond({ id, accept: action === 'accept' }).unwrap()
      if (room) void navigate(`/${room.mode}/${room.roomId}`)
      else setFeedback({ area: 'invitations', text: 'Invitation dismissed.' })
    } catch { setFeedback({ area: 'invitations', text: 'This invitation is no longer available or could not be updated.', error: true }) }
  }

  const friends = social?.friends.filter(friend => friend.status === 'friend') ?? []
  const requests = social?.friends.filter(friend => friend.status !== 'friend') ?? []
  const invites = social?.invitations ?? []
  const busy = changing || inviting || responding || opening

  function feedbackFor(area: NonNullable<typeof feedback>["area"]) {
    return feedback?.area === area && <p role={feedback.error ? 'alert' : 'status'} className="text-sm">{feedback.text}</p>
  }

  const searchFirst = !invites.some(invite => invite.incoming || invite.status === "accepted") && !requests.some(request => request.status === "incoming")
  const searchPanel = <Card key="search" asChild className="account-card">
      <section aria-labelledby="friend-search-heading">
        <h2 id="friend-search-heading">Find a player</h2>
        <form className="friend-search" onSubmit={event => { event.preventDefault(); if (!searching && username.trim()) void find() }}>
          <label className="setup-field">Username<Input value={username} onChange={event => setUsername(event.target.value)} disabled={searching} required /></label>
          <Button type="submit" variant="primary" disabled={searching || !username.trim()}>{searching ? 'Finding player…' : 'Find player'}</Button>
        </form>
        {found && <div className="friend-row">
          <div className="friend-row-title"><strong>{found.username}</strong></div>
          {social?.friends.some(friend => friend.id === found.id) ? <StatusLabel>Already connected or requested</StatusLabel> :
            <div className="account-card-actions"><Button variant="primary" disabled={busy} onClick={() => void update(found.id, 'request')}>Send friend request</Button></div>}
        </div>}
        {feedbackFor('search')}
      </section>
    </Card>

  const inbox = social && <div key="inbox" className="account-two-columns">
        <Card asChild className="account-card"><section aria-labelledby="game-invites">
          <h2 id="game-invites">Game invitations</h2>
          {feedbackFor('invitations')}
          {invites.length === 0 ? <EmptyState>No game invitations.</EmptyState> : <div className="friend-list">
            {invites.map(item => <article key={item.id} className="friend-row" aria-label={`Invitation ${item.incoming ? 'from' : 'to'} ${item.username}`}>
              <div className="friend-row-title"><strong>{item.username}</strong><span className="account-card-copy">{modeNames[item.mode]}</span></div>
              <StatusLabel tone={item.status === 'accepted' ? 'positive' : 'warning'}>{item.status === 'accepted' ? 'Accepted' : item.incoming ? 'Incoming invitation' : 'Waiting for response'}</StatusLabel>
              <div className="account-card-actions">
                {item.status === 'accepted' ? <Button variant="primary" disabled={busy} onClick={() => void reply(item.id, 'open')}>Open room</Button> : <>
                  {item.incoming && <Button variant="primary" disabled={busy} onClick={() => void reply(item.id, 'accept')}>Accept invitation</Button>}
                  <Button disabled={busy} onClick={() => void reply(item.id, 'decline')}>{item.incoming ? 'Decline invitation' : 'Cancel invitation'}</Button>
                </>}
              </div>
            </article>)}
          </div>}
        </section></Card>
        <Card asChild className="account-card"><section aria-labelledby="friend-requests">
          <h2 id="friend-requests">Friend requests</h2>
          {feedbackFor('requests')}
          {requests.length === 0 ? <EmptyState>No pending friend requests.</EmptyState> : <div className="friend-list">
            {requests.map(friend => <article className="friend-row" key={friend.id} aria-label={friend.username}>
              <div className="friend-row-title"><strong>{friend.username}</strong></div>
              <StatusLabel tone="warning">{friend.status === 'incoming' ? 'Incoming request' : 'Request sent'}</StatusLabel>
              <div className="account-card-actions">
                {friend.status === 'incoming' && <Button variant="primary" disabled={busy} onClick={() => void update(friend.id, 'accept')}>Accept request</Button>}
                <Button disabled={busy} onClick={() => void update(friend.id, 'remove')}>{friend.status === 'incoming' ? 'Decline request' : 'Cancel request'}</Button>
              </div>
            </article>)}
          </div>}
        </section></Card>
      </div>

  return <AccountPage title="Friends" description="Connect with other players and invite them to private games.">
    {isError && <RetryState message="Could not load friends." action="Retry" onRetry={() => void refetch()} />}
    {!social && !isError && <LoadingState message="Loading friends…" />}
    {searchFirst ? [searchPanel, inbox] : [inbox, searchPanel]}
    {social && (
      <section aria-labelledby="friends-list" className="account-section">
        <h2 id="friends-list">Your friends</h2>
        {feedbackFor('friends')}
        {friends.length === 0 ? <EmptyState>Find a player by username to add your first friend.</EmptyState> : <div className="account-card-grid">
          {friends.map(friend => <FriendCard key={friend.id} friend={friend} modes={social.availableModes} busy={busy}
            onInvite={mode => void send(friend.id, mode)} onRemove={() => void update(friend.id, 'remove')} />)}
        </div>}
      </section>
    )}
  </AccountPage>
}

function FriendCard({ friend, modes, busy, onInvite, onRemove }: {
  friend: Friend; modes: Mode[]; busy: boolean; onInvite: (mode: Mode) => void; onRemove: () => void
}) {
  const [mode, setMode] = useState<Mode>()
  const selected = mode && modes.includes(mode) ? mode : modes[0]
  return <Card asChild className="account-card friend-card"><article aria-label={friend.username}>
    <h3>{friend.username}</h3>
    <StatusLabel tone={friend.online ? 'positive' : 'neutral'}>{friend.online ? 'Online' : 'Offline'}</StatusLabel>
    <div className="account-card-actions">
      {selected && <>
        <label className="setup-field">Game <NativeSelect disabled={busy} value={selected} onChange={event => setMode(event.target.value as Mode)}>
          {modes.map(item => <option key={item} value={item}>{modeNames[item]}</option>)}
        </NativeSelect></label>
        <Button variant="primary" disabled={busy} onClick={() => onInvite(selected)}>Invite to game</Button>
      </>}
      <Button disabled={busy} onClick={onRemove}>Remove friend</Button>
    </div>
  </article></Card>
}
