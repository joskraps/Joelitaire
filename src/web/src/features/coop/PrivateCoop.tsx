import { hasHttpStatus } from '@/app/request'
import { Button } from '@/components/ui/button'
import { useState } from 'react'
import { useNavigate, useParams } from 'react-router'
import type { ModeAvailability } from '../home/modesApi'
import { CoopPlay } from './CoopPlay'
import { useCoopRoomsQuery, useCreateCoopMutation, useJoinCoopMutation } from './coopApi'

export function PrivateCoop({ accountId, mode, competitive = false }: { accountId: string; mode?: ModeAvailability; competitive?: boolean }) {
  const { roomId } = useParams()
  const title = competitive ? 'Shared-board competition' : 'Private co-op'
  if (!mode?.playable) return <main className="page-shell"><h1>{title}</h1><p role="status">
    {mode ? title + ' is currently unavailable.' : 'Checking game availability…'}</p></main>
  return roomId ? <CoopPlay key={roomId} id={roomId} competitive={competitive} /> : <Rooms accountId={accountId} competitive={competitive} />
}

function Rooms({ accountId, competitive }: { accountId: string; competitive: boolean }) {
  const navigate = useNavigate()
  const route = competitive ? 'competition' : 'coop'
  const { currentData: rooms, isError, refetch } = useCoopRoomsQuery({ accountId, competitive }, { refetchOnMountOrArgChange: true })
  const [create, { isLoading: creating }] = useCreateCoopMutation()
  const [join, { isLoading: joining }] = useJoinCoopMutation()
  const [code, setCode] = useState('')
  const [error, setError] = useState('')

  async function open(joiningRoom: boolean) {
    setError('')
    const id = code.trim()
    if (joiningRoom && !/^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i.test(id)) {
      setError('Enter a valid invite code.')
      return
    }
    try {
      const room = await (joiningRoom ? join({ id, competitive }) : create(competitive)).unwrap()
      void navigate(`/${route}/${room.id}`)
    } catch (failure) {
      setError(hasHttpStatus(failure, 429) ? 'Too many room requests. Wait a moment and try again.' : 'Could not open the private room.')
    }
  }

  return <main className="page-shell">
    <h1>{competitive ? 'Shared-board competition' : 'Private co-op'}</h1>
    <p>{competitive ? 'Take turns on one board and compete for the highest score.' : 'Take turns on one board and build all four foundations together.'}</p>
    <div className="actions my-3">
      <Button variant="primary" disabled={creating || joining} onClick={() => void open(false)}>Create private room</Button>
    </div>
    <form className="actions my-3" onSubmit={event => { event.preventDefault(); void open(true) }}>
      <label>Invite code <input className="rounded border bg-card p-2" value={code} onChange={event => setCode(event.target.value)} /></label>
      <Button type="submit" disabled={creating || joining}>Join private room</Button>
    </form>
    {error && <p role="alert">{error}</p>}
    {isError && <Button onClick={() => void refetch()}>Retry rooms</Button>}
    {!!rooms?.length && <section><h2>Your active rooms</h2>
      <ul className="grid gap-2">{rooms.map(id => <li key={id}><a className="underline" href={`#${route}/${id}`}>Resume room · {id.slice(0, 8)}</a></li>)}</ul>
    </section>}
  </main>
}
