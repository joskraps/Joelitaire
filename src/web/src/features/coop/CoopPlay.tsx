import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { RoomInvitation } from '@/components/ui/room-invitation'
import { Input } from '@/components/ui/input'
import { PageHeading } from '@/components/ui/page-heading'
import { useCallback, useEffect, useRef, useState } from 'react'
import { useDispatch } from 'react-redux'
import { api } from '@/app/api'
import { hasHttpStatus } from '@/app/request'
import { Board } from '../gameplay/Board'
import { GameplayHelp } from '../gameplay/GameplayHelp'
import { GameResult } from '../gameplay/GameResult'
import { useCoopActionMutation, useCoopPresenceMutation, useLazyReadCoopQuery } from './coopApi'
import type { CoopAction, CoopCommand, CoopRoom } from './coopApi'

export function CoopPlay({ id, competitive = false }: { id: string; competitive?: boolean }) {
  const dispatch = useDispatch()
  const [room, setRoom] = useState<CoopRoom>()
  const [error, setError] = useState('')
  const [pending, setPending] = useState<CoopCommand>()
  const [leaving, setLeaving] = useState(false)
  const sending = useRef(false)
  const [read] = useLazyReadCoopQuery()
  const [presence] = useCoopPresenceMutation()
  const [act, { isLoading }] = useCoopActionMutation()

  const receive = useCallback((snapshot: CoopRoom) => {
    setRoom(previous => previous && previous.version > snapshot.version ? previous : snapshot)
  }, [])

  const refresh = useCallback(() => {
    void read({ id, competitive }).unwrap().then(receive, failure => {
      if (hasHttpStatus(failure, 404)) {
        setRoom(undefined)
        setPending(undefined)
        setLeaving(false)
      }
      setError('Could not open the room.')
    })
  }, [id, competitive, read, receive])

  useEffect(() => {
    refresh()
    const contact = () => void presence({ id, competitive }).unwrap().then(receive, () => {})
    const events = new EventSource('/api/realtime/events')
    events.addEventListener('connected', () => { contact(); refresh() })
    events.addEventListener('coop.changed', refresh)
    const interval = window.setInterval(contact, 5000)
    return () => { events.close(); window.clearInterval(interval) }
  }, [id, competitive, presence, receive, refresh])

  useEffect(() => {
    if (room && room.status !== 'playing' && room.status !== 'lobby') dispatch(api.util.invalidateTags(['Profile']))
  }, [dispatch, room?.status])

  async function send(command: CoopCommand) {
    if (sending.current) return
    sending.current = true
    setError('')
    setPending(command)
    try {
      receive(await act({ id, command, competitive }).unwrap())
      setPending(undefined)
      setLeaving(false)
    } catch (failure) {
      const status = typeof failure === 'object' && failure !== null && 'status' in failure ? failure.status : undefined
      if (status === 409 || status === 400 || status === 404) {
        setPending(undefined)
        setError('The action is no longer available. Check the updated room.')
        refresh()
      } else setError('Could not acknowledge the action. Retry the same action.')
    } finally {
      sending.current = false
    }
  }

  function play(action: CoopAction) {
    if (!room || pending) return
    void send({ ...action, commandId: crypto.randomUUID(), expectedVersion: room.version })
  }

  const busy = !!pending || isLoading
  const partner = competitive ? 'Opponent' : 'Partner'
  const preparing = !room || room.status === 'lobby'
  const title = competitive ? 'Shared-board competition' : 'Private co-op'
  const mode = competitive ? 'competition' : 'coop'
  return <main className={preparing ? 'page-shell' : 'page-shell game-page'}>
    {preparing ? <PageHeading title={title} description="Share the invite code and ready up to begin." centered
      actions={<Button asChild><a href={competitive ? '#competition' : '#coop'}>Rooms</a></Button>} /> : <div className="table-header">
      <div className="game-heading">
        <h1>{competitive ? 'Shared-board competition' : 'Private co-op'}</h1>
        {room?.status === 'playing' && <p className="game-score" role="status">
          {room.yourTurn ? 'Your turn' : partner + '’s turn'} · {partner} {room.partnerConnected ? 'connected' : 'reconnecting'}
        </p>}
        {competitive && room?.game && <p className="game-score">You <strong>{room.yourScore}</strong> · Opponent <strong>{room.opponentScore}</strong></p>}
      </div>
      {room?.status === 'playing' && <Button asChild><a href={`#${mode}`}>Rooms</a></Button>}
    </div>}
    {!room && <p role="status">Loading room…</p>}
    {room?.status === 'lobby' && <div className="setup-shell"><Card asChild className="setup-panel"><section aria-label="Private room">
      <div className="setup-panel-heading"><h2>Private room</h2></div>
      {room.isHost ? <RoomInvitation mode={mode} id={room.id} /> :
        <label className="setup-field">Invite code <Input readOnly value={room.id} /></label>}
      <div className="setup-room-status">
        <p role="status">{room.guestJoined ? 'Both players connected' : 'Waiting for a second player.'}</p>
        <p>Host {room.hostReady ? 'ready' : 'not ready'} · Guest {room.guestReady ? 'ready' : 'not ready'}</p>
        {room.guestJoined && (room.isHost ? room.hostReady && !room.guestReady : room.guestReady && !room.hostReady) &&
          <p role="status">Waiting for your friend to ready up.</p>}
      </div>
      <div className="setup-actions">
        <Button variant={room.hostReady && room.guestReady ? 'outline' : 'primary'} disabled={busy} onClick={() => play({ action: (room.isHost ? room.hostReady : room.guestReady) ? 'unready' : 'ready' })}>
          {(room.isHost ? room.hostReady : room.guestReady) ? 'Not ready' : 'Ready'}</Button>
        {room.isHost && <Button variant="primary" disabled={busy || !room.hostReady || !room.guestReady} onClick={() => play({ action: 'start' })}>{competitive ? 'Start competition' : 'Start co-op'}</Button>}
        <Button disabled={busy} onClick={() => setLeaving(true)}>Leave room</Button>
      </div>
    </section></Card></div>}
    {room?.status === 'playing' && <>
      <div className="actions my-2">
        <Button disabled={busy || !room.yourTurn} onClick={() => play({ action: 'pass' })}>Pass turn</Button>
        {!competitive && <Button disabled={busy} onClick={() => play({ action: room.youConcede ? 'withdraw' : 'concede' })}>
          {room.youConcede ? 'Withdraw concession' : room.partnerConcedes ? 'Agree to concede' : 'Request concession'}
        </Button>}
        <Button disabled={busy} onClick={() => setLeaving(true)}>{competitive ? 'Concede' : 'Leave game'}</Button>
        <GameplayHelp coop competitive={competitive} />
      </div>
      {room.partnerConcedes && <p role="status">Your partner requested concession.</p>}
      {room.youConcede && <p role="status">Waiting for your partner to agree.</p>}
    </>}
    {leaving && <section className={preparing ? 'notice setup-shell' : 'notice'} aria-label="Confirm leaving">
      <p>{room?.status === 'playing' ? (competitive ? 'Concede and forfeit this game?' : 'Leave and abandon the game for both players?') : 'Leave the private room?'}</p>
      <div className="actions"><Button disabled={busy} onClick={() => play({ action: 'leave' })}>Confirm leave</Button>
        <Button disabled={busy} onClick={() => setLeaving(false)}>Stay</Button></div>
    </section>}
    {room && room.status !== 'playing' && room.status !== 'lobby' && <GameResult
      message={room.status === 'won' ? (competitive ? 'You won!' : 'You completed the board together!') : room.status === 'lost' ? (competitive ? 'You lost.' : 'Both players conceded.') : room.status === 'draw' ? 'Draw.' :
        room.status === 'abandoned' ? 'Game abandoned.' : 'Room closed.'}
      next={{ href: `#${mode}`, label: 'Back to rooms' }}
      results={{ href: `#history?view=${mode}-history`, label: 'View game history' }}
    />}
    {error && <p role="alert">{error}</p>}
    {pending && !isLoading && <Button onClick={() => void send(pending)}>Retry action</Button>}
    {room?.game && <Board game={room.game} version={room.version} manualFlip disabled={room.status !== 'playing' || !room.yourTurn || busy || leaving} onAction={play} />}
    {!room && error && <Button onClick={() => { setError(''); refresh() }}>Retry room</Button>}
  </main>
}
