import { PageHeading } from '@/components/ui/page-heading'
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
  const [feedback, setFeedback] = useState<{ text: string; error?: boolean }>()
  const [search, { isFetching: searching }] = useLazySearchFriendQuery()
  const [change, { isLoading: changing }] = useChangeFriendMutation()
  const [invite, { isLoading: inviting }] = useSendInvitationMutation()
  const [respond, { isLoading: responding }] = useRespondInvitationMutation()
  const [open, { isLoading: opening }] = useOpenInvitationMutation()

  async function find() {
    setFound(undefined)
    setFeedback(undefined)
    try { setFound(await search(username.trim()).unwrap()) }
    catch (error) { setFeedback({ text: hasHttpStatus(error, 429) ? 'Too many searches. Wait a moment and try again.' : 'No player found with that username.', error: true }) }
  }

  async function update(id: string, action: 'request' | 'accept' | 'remove') {
    setFeedback(undefined)
    try {
      await change({ id, action }).unwrap()
      setFeedback({ text: action === 'request' ? 'Friend request sent.' : action === 'accept' ? 'Friend request accepted.' : 'Friend or request removed.' })
      if (action === 'request') setFound(undefined)
    } catch (error) { setFeedback({ text: hasHttpStatus(error, 429) ? 'Friend request limit reached. Wait or cancel a pending request before trying again.' : 'Could not update the friendship. Please try again.', error: true }) }
  }

  async function send(id: string, mode: Mode) {
    setFeedback(undefined)
    try {
      await invite({ id, mode }).unwrap()
      setFeedback({ text: 'Game invitation sent.' })
    } catch (error) { setFeedback({ text: hasHttpStatus(error, 429) ? 'Invitation limit reached. Wait before sending another invitation.' : 'Could not send the invitation. Check that the mode is available and no invitation is pending.', error: true }) }
  }

  async function reply(id: string, action: 'accept' | 'decline' | 'open') {
    setFeedback(undefined)
    try {
      const room = action === 'open' ? await open(id).unwrap() : await respond({ id, accept: action === 'accept' }).unwrap()
      if (room) void navigate(`/${room.mode}/${room.roomId}`)
      else setFeedback({ text: 'Invitation dismissed.' })
    } catch { setFeedback({ text: 'This invitation is no longer available or could not be updated.', error: true }) }
  }

  const friends = social?.friends.filter(friend => friend.status === 'friend') ?? []
  const requests = social?.friends.filter(friend => friend.status !== 'friend') ?? []
  const invites = social?.invitations ?? []
  const busy = changing || inviting || responding || opening

  return <main className="page-shell">
    <PageHeading title="Friends" />
    <form className="actions my-3 items-end" onSubmit={event => { event.preventDefault(); void find() }}>
      <label className="setup-field">Username<Input value={username} onChange={event => setUsername(event.target.value)} required /></label>
      <Button type="submit" disabled={searching || !username.trim()}>Find player</Button>
    </form>
    {found && <div className="actions my-3">
      <strong>{found.username}</strong>
      {social?.friends.some(friend => friend.id === found.id) ? <span>Already connected or requested</span> :
        <Button disabled={busy} onClick={() => void update(found.id, 'request')}>Send friend request</Button>}
    </div>}
    {feedback && <p role={feedback.error ? 'alert' : 'status'} className="notice my-2">{feedback.text}</p>}
    {isError && <div className="actions"><p role="alert">Could not load friends.</p><Button onClick={() => void refetch()}>Retry</Button></div>}
    {!social && !isError && <p role="status">Loading friends…</p>}
    {social && <>
      <section aria-labelledby="game-invites" className="mt-5">
        <h2 id="game-invites">Game invitations</h2>
        {invites.length === 0 && <p className="text-muted-foreground">No game invitations.</p>}
        <div className="grid gap-2 mt-2">
          {invites.map(item => <Card key={item.id} asChild><article className="grid gap-2" aria-label={`Invitation ${item.incoming ? 'from' : 'to'} ${item.username}`}>
            <p><strong>{item.username}</strong> · {modeNames[item.mode]}</p>
            {item.status === 'accepted' ? <div className="actions"><span>Accepted</span>
              <Button disabled={busy} onClick={() => void reply(item.id, 'open')}>Open room</Button></div> :
              <div className="actions">
                <span>{item.incoming ? 'Incoming invitation' : 'Waiting for response'}</span>
                {item.incoming && <Button variant="primary" disabled={busy} onClick={() => void reply(item.id, 'accept')}>Accept invitation</Button>}
                <Button disabled={busy} onClick={() => void reply(item.id, 'decline')}>{item.incoming ? 'Decline invitation' : 'Cancel invitation'}</Button>
              </div>}
          </article></Card>)}
        </div>
      </section>
      <section aria-labelledby="friend-requests" className="mt-5">
        <h2 id="friend-requests">Friend requests</h2>
        {requests.length === 0 && <p className="text-muted-foreground">No pending friend requests.</p>}
        <div className="grid gap-2 mt-2">
          {requests.map(friend => <Card key={friend.id} asChild><article className="grid gap-2" aria-label={friend.username}>
            <p><strong>{friend.username}</strong> · {friend.status === 'incoming' ? 'Incoming request' : 'Request sent'}</p>
            <div className="actions">
              {friend.status === 'incoming' && <Button disabled={busy} onClick={() => void update(friend.id, 'accept')}>Accept request</Button>}
              <Button disabled={busy} onClick={() => void update(friend.id, 'remove')}>{friend.status === 'incoming' ? 'Decline request' : 'Cancel request'}</Button>
            </div>
          </article></Card>)}
        </div>
      </section>
      <section aria-labelledby="friends-list" className="mt-5">
        <h2 id="friends-list">Your friends</h2>
        {friends.length === 0 && <p className="text-muted-foreground">Find a player by username to add your first friend.</p>}
        <div className="mode-grid">
          {friends.map(friend => <FriendCard key={friend.id} friend={friend} modes={social.availableModes} busy={busy}
            onInvite={mode => void send(friend.id, mode)} onRemove={() => void update(friend.id, 'remove')} />)}
        </div>
      </section>
    </>}
  </main>
}

function FriendCard({ friend, modes, busy, onInvite, onRemove }: {
  friend: Friend; modes: Mode[]; busy: boolean; onInvite: (mode: Mode) => void; onRemove: () => void
}) {
  const [mode, setMode] = useState<Mode>()
  const selected = mode && modes.includes(mode) ? mode : modes[0]
  return <Card asChild><article aria-label={friend.username}>
    <h3>{friend.username}</h3>
    <p className="text-sm"><span className={friend.online ? 'text-connection-good' : 'text-muted-foreground'}>●</span> {friend.online ? 'Online' : 'Offline'}</p>
    {selected && <div className="actions">
      <label>Game <NativeSelect value={selected} onChange={event => setMode(event.target.value as Mode)}>
        {modes.map(item => <option key={item} value={item}>{modeNames[item]}</option>)}
      </NativeSelect></label>
      <Button variant="primary" disabled={busy} onClick={() => onInvite(selected)}>Invite to game</Button>
    </div>}
    <Button disabled={busy} onClick={onRemove}>Remove friend</Button>
  </article></Card>
}
