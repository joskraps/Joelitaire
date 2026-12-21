import { useNavigate } from 'react-router'
import { hasHttpStatus } from '@/app/request'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { NativeSelect } from '@/components/ui/native-select'
import { Card } from '@/components/ui/card'
import { useCallback, useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { useChangeRaceRoomMutation, useLazyRaceRoomQuery } from './raceApi'
import type { LobbyConnection, RaceRoom, RaceSettings } from './raceApi'
import { qualityLabel, useConnectionQuality } from './useConnectionQuality'
import { useLobbyUpdates } from './useLobbyUpdates'

const inviteFormat = /^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/i

export function RaceLobby({ roomId }: { roomId?: string }) {
  const navigate = useNavigate()
  const [invite, setInvite] = useState('')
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
      <div className="table-header"><h1>Player Exhibition</h1></div>
      {error && <p role="alert">{error}</p>}
      {!roomId ? (
        <div className="mode-grid">
          <Button variant="primary" disabled={change.isLoading} onClick={() => void submit('', 'POST')}>Create race room</Button>
          <form className="grid content-start gap-2" onSubmit={(event) => {
            event.preventDefault()
            if (inviteFormat.test(invite.trim())) void submit(`${invite.trim()}/join`, 'POST')
            else setError('Enter a valid race invite code.')
          }}>
            <label className="grid gap-2">Invite code <Input value={invite} onChange={(event) => setInvite(event.target.value)} required /></label>
            <Button disabled={change.isLoading}>Join race room</Button>
          </form>
        </div>
      ) : room?.id === roomId ? (
        <Card asChild>
          <section aria-label="Race lobby">
            <p>Invite code <code>{room.id}</code></p>
            <p role="status">{room.guestJoined ? 'Two players connected to the room.' : 'Waiting for a second player.'}</p>
            <p>Host connection {qualityLabel(connection?.hostMilliseconds)}</p>
            {room.guestJoined && <p>Guest connection {qualityLabel(connection?.guestMilliseconds)}</p>}
            <p>Host {room.hostReady ? 'ready' : 'not ready'} · Guest {room.guestReady ? 'ready' : 'not ready'}</p>
            {room.isHost ? (
              <form key={room.revision} onSubmit={saveSettings}>
                <label className="flex flex-wrap items-center gap-2">Draw <NativeSelect name="draw" defaultValue={room.drawCount}><option value="1">Draw One</option><option value="3">Draw Three</option></NativeSelect></label>
                <label className="flex flex-wrap items-center gap-2">Time mode <NativeSelect name="timeMode" defaultValue={room.countdownMinutes === null ? 'elapsed' : 'countdown'}>
                  <option value="countdown">Countdown</option><option value="elapsed">Elapsed Time</option>
                </NativeSelect></label>
                <label className="flex flex-wrap items-center gap-2">Countdown minutes <Input className="w-24" name="minutes" type="number" min="1" max="30" defaultValue={room.countdownMinutes ?? 10} required /></label>
                <label><input name="solvable" type="checkbox" defaultChecked={room.guaranteedSolvable} /> Guaranteed Solvable</label>
                <Button disabled={change.isLoading}>Save settings</Button>
              </form>
            ) : <p>Draw {room.drawCount === 1 ? 'One' : 'Three'} · {room.countdownMinutes === null ? 'Elapsed Time' : `${room.countdownMinutes} minute countdown`} · {room.guaranteedSolvable ? 'Guaranteed Solvable' : 'Random'}</p>}
            <Button disabled={change.isLoading} onClick={() => void submit(
              `${room.id}/ready?ready=${!(room.isHost ? room.hostReady : room.guestReady)}`, 'PUT',
            )}>{(room.isHost ? room.hostReady : room.guestReady) ? 'Mark as not ready' : 'Ready'}</Button>

          </section>
        </Card>
      ) : !error && <p role="status">{read.isFetching ? 'Loading race room…' : 'Opening race room…'}</p>}
    </main>
  )
}
