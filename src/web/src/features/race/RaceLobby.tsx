import { useNavigate } from 'react-router'
import { hasHttpStatus } from '@/app/request'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { NativeSelect } from '@/components/ui/native-select'
import { Card } from '@/components/ui/card'
import { PageHeading } from '@/components/ui/page-heading'
import { inviteCode, RoomInvitation } from '@/components/ui/room-invitation'
import { useCallback, useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { useChangeRaceRoomMutation, useLazyRaceRoomQuery } from './raceApi'
import type { LobbyConnection, RaceRoom, RaceSettings } from './raceApi'
import { qualityLabel, useConnectionQuality } from './useConnectionQuality'
import { useLobbyUpdates } from './useLobbyUpdates'

export function RaceLobby({ roomId, invitation }: { roomId?: string; invitation: string }) {
  const navigate = useNavigate()
  const [invite, setInvite] = useState(invitation)
  const [room, setRoom] = useState<RaceRoom>()
  const [error, setError] = useState('')
  const [readRoom, read] = useLazyRaceRoomQuery()
  const [changeRoom, change] = useChangeRaceRoomMutation()

  const receive = useCallback((incoming: RaceRoom) => {
    setRoom((previous) => previous?.id === incoming.id && previous.revision > incoming.revision ? previous : incoming)
  }, [])
  const refresh = useCallback(() => {
    if (!roomId) return
    void readRoom(roomId).unwrap().then(receive, failure => {
      if (hasHttpStatus(failure, 404)) setRoom(undefined)
      setError('Could not open this race room.')
    })
  }, [roomId, readRoom, receive])

  useEffect(refresh, [refresh])
  const [connectionUpdate, setConnectionUpdate] = useState<LobbyConnection>()
  useLobbyUpdates(roomId, receive, refresh, setConnectionUpdate)
  const connection = useConnectionQuality(room?.startsAt ? undefined : room?.id, connectionUpdate)
  useEffect(() => {
    if (room?.startsAt && room.id === roomId) void navigate(`/race/${room.id}/play`, { replace: true })
  }, [navigate, room, roomId])

  async function submit(path: string, method: 'POST' | 'PUT', body?: RaceSettings) {
    setError('')
    try {
      const next = await changeRoom({ path, method, body }).unwrap()
      receive(next)
      if (roomId !== next.id) void navigate(`/race/${next.id}`)
    } catch (failure) {
      if (typeof failure === 'object' && failure && 'status' in failure && failure.status === 409 && roomId) refresh()
      setError(hasHttpStatus(failure, 429) ? 'Too many room requests. Wait a moment and try again.' : 'Could not update the race room. Check the invite or try again.')
    }
  }

  function saveSettings(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    if (!room) return
    void submit(`${room.id}/settings`, 'PUT', {
      drawCount: Number(fields.get('draw')),
      countdownMinutes: fields.get('timeMode') === 'elapsed' ? null : Number(fields.get('minutes')),
      guaranteedSolvable: fields.has('solvable'),
    })
  }

  return (
    <main className="page-shell">
      <PageHeading title="Player Exhibition" description="Create or join a private race and compete on separate copies of the same deal." centered />
      <div className="setup-shell">
        {error && <p role="alert" className="text-sm">{error}</p>}
        {!roomId ? <>
          {!invitation && <Card asChild className="setup-panel"><section>
            <div className="setup-panel-heading"><h2>Create a room</h2><p>Share an invite link with a friend.</p></div>
            <div className="setup-actions"><Button variant="primary" disabled={change.isLoading} onClick={() => void submit('', 'POST')}>Create race room</Button></div>
          </section></Card>}
          <Card asChild className="setup-panel"><form onSubmit={(event) => {
            event.preventDefault()
            if (inviteCode(invite.trim())) void submit(`${invite.trim()}/join`, 'POST')
            else setError('Enter a valid race invite code.')
          }}>
            <div className="setup-panel-heading"><h2>{invitation ? 'Join your friend' : 'Join a room'}</h2></div>
            <label className="setup-field">Invite code <Input value={invite} onChange={(event) => setInvite(event.target.value)} required disabled={change.isLoading} /></label>
            <div className="setup-actions"><Button variant={invitation ? 'primary' : 'outline'} disabled={change.isLoading}>Join race room</Button></div>
          </form></Card>
        </> : room?.id === roomId ? (
          <Card asChild className="setup-panel">
            <section aria-label="Race lobby">
              <div className="setup-panel-heading"><h2>Race lobby</h2></div>
              {room.isHost && <RoomInvitation mode="race" id={room.id} />}
              <div className="setup-room-status">
                <p role="status">{room.guestJoined ? 'Two players connected to the room.' : 'Waiting for a second player.'}</p>
                <p>Host connection {qualityLabel(connection?.hostMilliseconds)}</p>
                {room.guestJoined && <p>Guest connection {qualityLabel(connection?.guestMilliseconds)}</p>}
                <p>Host {room.hostReady ? 'ready' : 'not ready'} · Guest {room.guestReady ? 'ready' : 'not ready'}</p>
                {room.guestJoined && (room.isHost ? room.hostReady && !room.guestReady : room.guestReady && !room.hostReady) &&
                  <p role="status">Waiting for your friend to ready up.</p>}
              </div>
              {room.isHost ? (
                <form className="setup-form border-t border-border pt-4" key={room.revision} onSubmit={saveSettings}>
                  <fieldset className="setup-form" disabled={change.isLoading}>
                    <legend className="mb-3 font-semibold">Race settings</legend>
                    <div className="setup-fields">
                      <label className="setup-field">Draw <NativeSelect name="draw" defaultValue={room.drawCount}><option value="1">Draw One</option><option value="3">Draw Three</option></NativeSelect></label>
                      <label className="setup-field">Time mode <NativeSelect name="timeMode" defaultValue={room.countdownMinutes === null ? 'elapsed' : 'countdown'}>
                        <option value="countdown">Countdown</option><option value="elapsed">Elapsed Time</option>
                      </NativeSelect></label>
                      <label className="setup-field">Countdown minutes <Input name="minutes" type="number" min="1" max="30" defaultValue={room.countdownMinutes ?? 10} required /></label>
                    </div>
                    <label className="setup-option"><input name="solvable" type="checkbox" defaultChecked={room.guaranteedSolvable} /> Guaranteed Solvable</label>
                  </fieldset>
                  <div className="setup-actions"><Button disabled={change.isLoading}>Save settings</Button></div>
                </form>
              ) : <p className="setup-status text-center">Draw {room.drawCount === 1 ? 'One' : 'Three'} · {room.countdownMinutes === null ? 'Elapsed Time' : `${room.countdownMinutes} minute countdown`} · {room.guaranteedSolvable ? 'Guaranteed Solvable' : 'Random'}</p>}
              <div className="setup-actions"><Button variant="primary" disabled={change.isLoading} onClick={() => void submit(
                `${room.id}/ready?ready=${!(room.isHost ? room.hostReady : room.guestReady)}`, 'PUT',
              )}>{(room.isHost ? room.hostReady : room.guestReady) ? 'Mark as not ready' : 'Ready'}</Button></div>
            </section>
          </Card>
        ) : !error && <p role="status" className="setup-status">{read.isFetching ? 'Loading race room…' : 'Opening race room…'}</p>}
        {change.isLoading && <p role="status" className="setup-status text-center">Updating room…</p>}
      </div>
    </main>
  )
}
