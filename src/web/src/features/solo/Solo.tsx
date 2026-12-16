import { Button } from '@/components/ui/button'
import { useCallback, useRef, useState } from 'react'
import { useDispatch } from 'react-redux'
import { useCreateGameMutation, useGetGameQuery, usePlayActionMutation, soloApi } from './soloApi'
import type { Game, GameOptions } from './soloApi'
import type { Action } from '../gameplay/boardTypes'
import type { AppDispatch } from '../../app/store'
import { Board } from '../gameplay/Board'
import { GameSetup } from './GameSetup'
import { GameClock } from './GameClock'

import { readSavedDeal, saveDeal } from './savedDeal'

type PendingCommand = { id: string; commandId: string; expectedVersion: number; move: Action }

function errorStatus(error: unknown) {
  return typeof error === 'object' && error !== null && 'status' in error ? error.status : undefined
}

export function Solo({ accountId, newDeal = false, onDealStarted, weeklyGameId, rankedMode = 'weekly' }: {
  accountId: string
  weeklyGameId?: string
  rankedMode?: 'weekly' | 'daily'
  newDeal?: boolean
  onDealStarted?: () => void
}) {
  const dispatch = useDispatch<AppDispatch>()
  const [id, setId] = useState(() => weeklyGameId ?? (newDeal ? '' : readSavedDeal(accountId)))
  const [configuring, setConfiguring] = useState(false)
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState<{ text: string; blocking: boolean }>()
  const [pending, setPending] = useState<PendingCommand>()
  const [conceding, setConceding] = useState(false)
  const locked = useRef(false)
  const gameKey = weeklyGameId ? `${rankedMode}/${id}` : id
  const { currentData: game, error, isFetching, fulfilledTimeStamp, refetch } = useGetGameQuery(gameKey, { skip: !id })
  const [createGame] = useCreateGameMutation()
  const [playAction] = usePlayActionMutation()
  const expired = errorStatus(error) === 404
  const active = game?.outcome === 'inProgress' && !expired

  async function run(operation: () => Promise<Game>, onSuccess?: (result: Game) => void, command?: PendingCommand) {
    if (locked.current) return
    locked.current = true
    setBusy(true)
    if (command) setPending(command)
    setMessage(undefined)
    try {
      const result = await operation()
      if (command) {
        dispatch(soloApi.util.updateQueryData('getGame', weeklyGameId ? gameKey : result.id, (current) => {
          if (result.version > current.version ||
            (result.version === current.version && Date.parse(result.serverTime) >= Date.parse(current.serverTime))) return result
        }))
        setPending(undefined)
      } else {
        await dispatch(soloApi.util.upsertQueryData('getGame', result.id, result))
      }
      onSuccess?.(result)
    } catch (failure) {
      const status = errorStatus(failure)
      const retryable = typeof status !== 'number' || status >= 500 || status === 408 || status === 429
      if (command && retryable) {
        setMessage({ text: 'Move acknowledgment unavailable. Retry the same move.', blocking: true })
        return
      }
      if (command) setPending(undefined)
      if (status === 409 || status === 404) {
        setMessage({ text: status === 409 ? 'The board changed. Check the refreshed board and try again.' : 'This saved deal is unavailable.', blocking: status === 404 })
        if (id) await refetch()
      } else if (status === 400) {
        setMessage({ text: 'That action isn’t allowed. Choose another move.', blocking: false })
      } else {
        setMessage({ text: 'Could not reach the game server. Try again.', blocking: true })
      }
    } finally {
      locked.current = false
      setBusy(false)
    }
  }

  function start(options: GameOptions) {
    void run(() => createGame(options).unwrap(), (result) => {
      setConfiguring(false)
      setId(result.id)
      setConceding(false)
      saveDeal(accountId, result.id)
      onDealStarted?.()
    })
  }

  const refreshClock = useCallback(() => {
    void refetch()
  }, [refetch])

  function act(move: Action) {
    if (!game || !active || pending || locked.current) return
    send({ id: gameKey, commandId: crypto.randomUUID(), expectedVersion: game.version, move })
  }

  function send(command: PendingCommand) {
    void run(() => playAction(command).unwrap(), () => setConceding(false), command)
  }

  return (
    <main className="page-shell">
      <div className="table-header">
        <div>
          <h1>{weeklyGameId ? (rankedMode === 'daily' ? 'Daily Solo' : 'Weekly Solo') : 'Single Player'}{game && !configuring && (game.drawCount === 3 ? ' · Draw three' : ' · Draw one')}</h1>
        </div>
        {active && (
          <div className="actions">
            <Button disabled={busy || !!pending || !game.canUndo || conceding} onClick={() => act({ action: 'undo' })}>Undo</Button>
            <Button disabled={busy || !!pending || conceding} onClick={() => setConceding(true)}>Concede</Button>
          </div>
        )}
        {!weeklyGameId && !active && !configuring && (game || expired) && <Button variant="primary" disabled={busy || !!pending} onClick={() => setConfiguring(true)}>New deal</Button>}
      </div>

      {weeklyGameId && <div className="actions my-3">
        <Button asChild><a href={`#${rankedMode}`}>Ranked standings</a></Button>
        {!game && isFetching && <p role="status">Loading your run…</p>}
        {!game && error && !expired && <Button onClick={() => void refetch()}>Retry ranked run</Button>}
      </div>}
      {!weeklyGameId && (configuring || (!game && !expired)) && (
        <section className="welcome">
          <h2>Set up a deal</h2>
          {!configuring && id && isFetching ? <p role="status">Loading your deal…</p> : (
            <GameSetup disabled={busy} onStart={start} />
          )}
          {!configuring && id && error && <div className="actions">
            <Button disabled={busy} onClick={() => void refetch()}>Retry saved deal</Button>
          </div>}
        </section>
      )}

      {conceding && active && (
        <section className="notice" aria-label="Confirm concession">
          <p>Concede this deal? It will count as a loss.</p>
          <div className="actions">
            <Button disabled={busy || !!pending} onClick={() => act({ action: 'concede' })}>Confirm concession</Button>
            <Button disabled={busy} onClick={() => setConceding(false)}>Keep playing</Button>
          </div>
        </section>
      )}

      {game && !expired && !configuring && (
        <>
          <div className="solo-stats">
            <span>Score: <strong>{game.score ?? '—'}</strong></span>
            {active && game.deadline && <GameClock key={game.serverTime} deadline={game.deadline}
              serverTime={game.serverTime} receivedAt={fulfilledTimeStamp ?? Date.now()} onZero={refreshClock} />}
            {active && !game.deadline && game.timerMinutes != null && (
              <span role="timer" aria-label="Time remaining">{game.timerMinutes}:00</span>
            )}
          </div>
          {game.outcome === 'inProgress'
            ? <p className="help">Drag a card or stack, or select it and then its destination. Double-click an eligible card to send it to its foundation.</p>
            : <p className="notice" role="status">{game.outcome === 'won' ? 'You won this deal.' : game.timedOut ? 'Time ran out.' : 'You conceded this deal.'}</p>}
          <Board key={game.id} version={game.version} game={game} disabled={busy || !!pending || !active || conceding} onAction={act} />
        </>
      )}

      {pending && !busy && <Button onClick={() => send(pending)}>Retry move</Button>}
      <p className="feedback" role={message?.blocking || expired ? 'alert' : 'status'}
        data-tone={message && !message.blocking ? 'warning' : undefined}>
        {busy && active ? 'Sending move…' : message?.text ?? (expired ? 'This saved deal is unavailable. Start a new deal to play again.' : '')}
      </p>
    </main>
  )
}
