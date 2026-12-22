import { hasHttpStatus } from '@/app/request'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { PageHeading } from '@/components/ui/page-heading'
import { useState } from 'react'
import { useNavigate, useParams } from 'react-router'
import type { ModeAvailability } from '../home/modesApi'
import { CoopPlay } from './CoopPlay'
import { useCoopRoomsQuery, useCreateCoopMutation, useJoinCoopMutation } from './coopApi'

export function PrivateCoop({ accountId, mode, competitive = false }: { accountId: string; mode?: ModeAvailability; competitive?: boolean }) {
  const { roomId } = useParams()
  const title = competitive ? 'Shared-board competition' : 'Private co-op'
  if (!mode?.playable) return <main className="page-shell"><PageHeading title={title} centered /><p role="status">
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
    <PageHeading title={competitive ? 'Shared-board competition' : 'Private co-op'} centered
      description={competitive ? 'Take turns on one board and compete for the highest score.' : 'Take turns on one board and build all four foundations together.'} />
    <div className="setup-shell">
      <Card asChild className="setup-panel"><section>
        <div className="setup-panel-heading"><h2>Create a room</h2><p>Share the invite code with another player.</p></div>
        <div className="setup-actions"><Button variant="primary" disabled={creating || joining} onClick={() => void open(false)}>{creating ? 'Creating room…' : 'Create private room'}</Button></div>
      </section></Card>
      <Card asChild className="setup-panel"><form onSubmit={event => { event.preventDefault(); void open(true) }}>
        <div className="setup-panel-heading"><h2>Join a room</h2></div>
        <label className="setup-field">Invite code <Input value={code} disabled={creating || joining} onChange={event => setCode(event.target.value)} /></label>
        <div className="setup-actions"><Button type="submit" disabled={creating || joining}>{joining ? 'Joining room…' : 'Join private room'}</Button></div>
      </form></Card>
      {error && <p role="alert" className="text-sm">{error}</p>}
      <Card asChild className="setup-panel"><section>
        <h2>Your active rooms</h2>
        {isError ? <div className="setup-actions"><p role="alert">Could not load rooms.</p><Button onClick={() => void refetch()}>Retry rooms</Button></div>
          : !rooms ? <p role="status" className="setup-status">Loading rooms…</p>
          : rooms.length ? <ul className="grid gap-2">{rooms.map(id => <li key={id}><Button className="w-full" asChild><a href={`#${route}/${id}`}>Resume room · {id.slice(0, 8)}</a></Button></li>)}</ul>
          : <p className="setup-status">No active rooms.</p>}
      </section></Card>
    </div>
  </main>
}
