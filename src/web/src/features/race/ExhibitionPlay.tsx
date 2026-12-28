import { api } from '@/app/api'
import { hasHttpStatus } from '@/app/request'
import { useDispatch } from 'react-redux'
import { Button } from '@/components/ui/button'
import { useCallback, useEffect, useRef, useState } from 'react'
import { Board } from '../gameplay/Board'
import { GameplayControls } from '../gameplay/GameplayControls'
import { ConcessionPrompt } from '../gameplay/ConcessionPrompt'
import { GameResult } from '../gameplay/GameResult'
import type { Action } from '../gameplay/boardTypes'
import { exhibitionSnapshot, useLazyReadBotMatchQuery, useMarkPresenceMutation, usePlayBotMatchMutation } from './botMatchApi'
import type { ExhibitionMatch } from './botMatchApi'

type PendingCommand = { commandId: string; expectedVersion: number; move: Action }

function clockLabel(seconds: number) {
  return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`
}

export function ExhibitionPlay({ id, human = false, ranked = false }: { id: string; human?: boolean; ranked?: boolean }) {
  const [snapshot, setSnapshot] = useState<{ match: ExhibitionMatch; receivedAt: number }>()
  const match = snapshot?.match
  const dispatch = useDispatch()
  const [localTime, setLocalTime] = useState(Date.now)
  const [error, setError] = useState('')
  const [moveRejected, setMoveRejected] = useState(false)
  const [pending, setPending] = useState<PendingCommand>()
  const [conceding, setConceding] = useState(false)
  const sending = useRef(false)
  const [live, setLive] = useState(false)
  const opponent = human ? 'Opponent' : 'Bot'
  const [presence] = useMarkPresenceMutation()
  const [read] = useLazyReadBotMatchQuery()
  const [play, { isLoading }] = usePlayBotMatchMutation()

  const receive = useCallback((incoming: ExhibitionMatch) => {
    if (incoming.id !== id) return
    const receivedAt = Date.now()
    setSnapshot((previous) => {
      if (previous && (previous.match.revision > incoming.revision ||
        (previous.match.revision === incoming.revision && Date.parse(previous.match.serverTime) > Date.parse(incoming.serverTime)))) {
        return previous
      }
      return { match: incoming, receivedAt }
    })
  }, [id])
  const refresh = useCallback(() => {
    void read({ id, human, ranked }).unwrap().then((snapshot) => {
      setError('')
      receive(snapshot)
    }, failure => {
      if (hasHttpStatus(failure, 404)) {
        setSnapshot(undefined)
        setPending(undefined)
      }
      setError('Could not open this race.')
    })
  }, [id, human, ranked, read, receive])

  useEffect(() => {
    refresh()
    const events = new EventSource('/api/realtime/events')
    events.addEventListener('connected', () => {
      setLive(true)
      if (human && !ranked) void presence({ id, ranked })
      refresh()
    })
    events.addEventListener('error', () => setLive(false))
    events.addEventListener(human ? 'race.player' : 'race.bot', (event: MessageEvent<string>) => {
      receive(exhibitionSnapshot(JSON.parse(event.data).data))
    })
    return () => events.close()
  }, [human, id, ranked, presence, receive, refresh])

  const waitingForScreens = ranked && match?.startsAt === null && !match.winner
  const hasMatch = match !== undefined
  useEffect(() => {
    if (!human || match?.winner) return
    if (ranked && (!hasMatch || waitingForScreens && !live)) return
    function heartbeat() {
      void presence({ id, ranked }).unwrap().then(() => {
        if (waitingForScreens) refresh()
      }, () => {})
    }
    if (ranked && live) heartbeat()
    const interval = window.setInterval(heartbeat, 5000)
    return () => window.clearInterval(interval)
  }, [human, id, ranked, hasMatch, live, match?.winner, presence, refresh, waitingForScreens])

  useEffect(() => {
    if (!ranked || !snapshot || !match?.startsAt || match.game || match.winner) return
    const untilReveal = Date.parse(match.startsAt) - Date.parse(match.serverTime) - (Date.now() - snapshot.receivedAt)
    const reveal = window.setTimeout(refresh, Math.max(250, untilReveal))
    return () => window.clearTimeout(reveal)
  }, [ranked, snapshot, match, refresh])

  useEffect(() => {
    const clock = window.setInterval(() => setLocalTime(Date.now()), 200)
    return () => window.clearInterval(clock)
  }, [])

  useEffect(() => {
    if (match?.winner) dispatch(api.util.invalidateTags(['Profile']))
  }, [dispatch, match?.winner])

  function act(move: Action) {
    if (!match?.game || pending || sending.current || !canPlay) return
    void send({ commandId: crypto.randomUUID(), expectedVersion: match.game.version, move })
  }

  async function send(command: PendingCommand) {
    if (sending.current) return
    sending.current = true
    setPending(command)
    setError('')
    setMoveRejected(false)
    try {
      receive(await play({ id, human, ranked, ...command }).unwrap())
      setPending(undefined)
    } catch (failure) {
      const status = typeof failure === 'object' && failure !== null && 'status' in failure ? failure.status : undefined
      if (status === 409 && failure && typeof failure === 'object' && 'data' in failure) {
        receive(exhibitionSnapshot(failure.data as ExhibitionMatch))
        setMoveRejected(true)
        setError('That move was rejected. The board is up to date.')
        setPending(undefined)
      } else if (typeof status === 'number' && status >= 400 && status < 500 && status !== 408 && status !== 429) {
        setError('Could not send the move.')
        setPending(undefined)
      } else {
        setError('Move acknowledgment unavailable. Retry the same move.')
      }
    } finally {
      sending.current = false
    }
  }

  const canPlay = match?.playerStatus === 'playing' && !match.winner
  const serverNow = snapshot ? Date.parse(snapshot.match.serverTime) + Math.max(0, localTime - snapshot.receivedAt) : 0
  const start = match?.startsAt ? Date.parse(match.startsAt) : 0
  const clockStart = match?.clockStartedAt === undefined ? start
    : match.clockStartedAt === null ? null : Date.parse(match.clockStartedAt)
  const clockEnd = match?.playerEndedAt
    ? Math.max(clockStart ?? start, Date.parse(match.playerEndedAt)) : serverNow
  const seconds = match?.deadline
    ? Math.max(0, Math.ceil((Date.parse(match.deadline) - clockEnd) / 1000))
    : clockStart === null ? (match?.countdownMinutes ?? 0) * 60
      : Math.max(0, Math.floor((clockEnd - clockStart) / 1000))

  const clockName = match?.deadline || match?.countdownMinutes != null ? 'Time remaining' : 'Elapsed time'

  return (
    <main className="page-shell game-page">
      <div className="table-header">
        <div className="game-heading">
          <h1>{ranked ? 'Ranked Race' : human ? 'Player Exhibition' : 'Bot Exhibition'}</h1>
          {match?.game && match.winner !== 'void' && <p className="game-score">Your score {match.game.score ?? '—'}</p>}
        </div>
        {match?.game && !match.winner && (
          <GameplayControls race
            undoDisabled={isLoading || !!pending || !canPlay || !match.game.canUndo || conceding}
            concedeDisabled={isLoading || !!pending || !canPlay || conceding}
            onUndo={() => void act({ action: 'undo' })}
            onConcede={() => setConceding(true)}
            clock={<span className="gameplay-mobile-clock" role="timer" aria-label={clockName}>{clockLabel(seconds)}</span>}
          />
        )}
      </div>
      {conceding && canPlay && <ConcessionPrompt message={human
        ? 'Concede your run? Your opponent can keep playing.' : 'Concede your run? This ends the race.'}
        onConfirm={() => { setConceding(false); act({ action: 'concede' }) }} onCancel={() => setConceding(false)} />}
      {error && !match?.game && <p role="alert">{error}</p>}
      {!match ? (error ? <Button onClick={refresh}>Retry race</Button> : <p role="status">Loading race…</p>) : (
        <>
          {match.winner ? (
            <GameResult
              message={(match.winner === 'void' ? 'Match voided' : match.winner === 'draw' ? 'Draw' : match.winner === 'player' ? 'You won' : `${opponent} won`) + (match.decidedBy ? ` · ${match.decidedBy}` : '')}
              next={{ href: ranked ? '#ranked' : human ? '#race' : '#race/bot', label: 'New race' }}
              results={{ href: `#history?view=${ranked ? 'ranked' : human ? 'player' : 'bot'}-history`, label: 'View game history' }}
            />
          ) : !live && <p role="status">Connecting to live updates…</p>}
          {match.winner === 'void' ? null : waitingForScreens ? <p role="status">Waiting for both game screens to load…</p> : !match.game ? <p role="status">Race starts in {Math.max(0, Math.ceil((start - serverNow) / 1000))}…</p> : (
            <>
              <div className="actions race-progress tabular-nums" aria-label="Race progress">
                <span className="race-progress-clock">{clockName} {clockLabel(seconds)}</span>
                <span>{opponent} score {match.opponentScore ?? '—'}</span>
                <span>{opponent} foundations {match.opponentFoundations} of 52</span>
                <span>{opponent} {match.opponentStatus}</span>
                {match.playerStatus === 'conceded' && <span>You conceded</span>}
              </div>
              {pending && !isLoading && <div className="game-retry actions"><p role="alert">{error}</p><Button onClick={() => void send(pending)}>Retry move</Button></div>}
              <Board version={match.game.version} game={match.game} disabled={isLoading || !!pending || !canPlay || conceding} onAction={(move) => void act(move)} />
              <p className="feedback" role={error && !moveRejected ? 'alert' : 'status'} data-tone={moveRejected ? 'warning' : undefined}>
                {isLoading ? 'Sending move…' : pending ? '' : error}
              </p>
            </>
          )}
        </>
      )}
    </main>
  )
}

