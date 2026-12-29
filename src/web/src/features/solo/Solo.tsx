import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { PageHeading } from '@/components/ui/page-heading'
import { useCallback, useRef, useState } from 'react'
import { useDispatch } from 'react-redux'
import { useCreateGameMutation, useGetGameQuery, usePlayActionMutation, soloApi } from './soloApi'
import type { GameOptions, ReceivedGame } from './soloApi'
import type { Action } from '../gameplay/boardTypes'
import type { AppDispatch } from '../../app/store'
import { Board } from '../gameplay/Board'
import { GameplayControls } from '../gameplay/GameplayControls'
import { ConcessionPrompt } from '../gameplay/ConcessionPrompt'
import { GameResult } from '../gameplay/GameResult'
import { GameSetup } from './GameSetup'
import { GameClock } from './GameClock'
import { BadgeEarnedNotice } from '../profile/achievements/BadgeEarnedNotice'

import { readSavedDeal, saveDeal } from './savedDeal'

type PendingCommand = { id: string; commandId: string; expectedVersion: number; move: Action }

function errorStatus(error: unknown) {
  return typeof error === 'object' && error !== null && 'status' in error ? error.status : undefined
}

export function Solo({ accountId, newDeal = false, onDealStarted, weeklyGameId, rankedMode = 'weekly', challengeGameId }: {
  accountId: string
  weeklyGameId?: string
  challengeGameId?: string
  rankedMode?: 'weekly' | 'daily'
  newDeal?: boolean
  onDealStarted?: () => void
}) {
  const dispatch = useDispatch<AppDispatch>()
  const hostedMode = challengeGameId ? 'challenges' : weeklyGameId ? rankedMode : undefined
  const [id, setId] = useState(() => challengeGameId ?? weeklyGameId ?? (newDeal ? '' : readSavedDeal(accountId)))
  const [configuring, setConfiguring] = useState(false)
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState<{ text: string; blocking: boolean }>()
  const [pending, setPending] = useState<PendingCommand>()
  const [conceding, setConceding] = useState(false)
  const [wonGameId, setWonGameId] = useState<string>()
  const locked = useRef(false)
  const gameKey = hostedMode ? `${hostedMode}/${id}` : id
  const { currentData: game, error, isFetching, refetch } = useGetGameQuery(gameKey, { skip: !id })
  const [createGame] = useCreateGameMutation()
  const [playAction] = usePlayActionMutation()
  const expired = errorStatus(error) === 404
  const active = game?.outcome === 'inProgress' && !expired

  async function run(operation: () => Promise<ReceivedGame>, onSuccess?: (result: ReceivedGame) => void, command?: PendingCommand) {
    if (locked.current) return
    locked.current = true
    setBusy(true)
    if (command) setPending(command)
    setMessage(undefined)
    try {
      const result = await operation()
      if (command) {
        dispatch(soloApi.util.updateQueryData('getGame', gameKey, (current) => {
          if (result.version > current.version ||
            (result.version === current.version && Date.parse(result.serverTime) >= Date.parse(current.serverTime))) return result
        }))
        setPending(undefined)
        if (!weeklyGameId && result.outcome === 'won') setWonGameId(result.id)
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

  const heading = challengeGameId ? game?.challenge?.name ?? 'Solo Challenge'
    : weeklyGameId ? (rankedMode === 'daily' ? 'Daily Solo' : 'Weekly Solo') : 'Single Player'

  const showSetup = !hostedMode && (configuring || (!game && !expired))

  return (
    <main className={showSetup ? "page-shell" : "page-shell game-page"}>
      {showSetup ? <PageHeading title="Single Player" description="Choose your draw setting and pace before dealing the cards." centered /> : <div className="table-header">
        <div className="game-heading">
          <h1>{heading}{game && !game.challenge && !configuring && (game.drawCount === 3 ? ' · Draw three' : ' · Draw one')}</h1>
          {game?.dailyPractice && <p className="game-score">Unranked practice</p>}
          {game?.dailyAttempt && <p className="game-score">Attempt {game.dailyAttempt} of 3 · {[100, 85, 70][game.dailyAttempt - 1]}% completion score</p>}
          {game && !expired && !configuring && (game.challenge
            ? <p className="game-score challenge-goal">{game.challenge.rule} <strong>{game.challenge.progress} / {game.challenge.goal}</strong></p>
            : <p className="game-score">Score: <strong>{game.score ?? '—'}</strong></p>)}
        </div>
        {active && !configuring && (
          <GameplayControls
            challenge={game.challenge}
            undoDisabled={busy || !!pending || !game.canUndo || conceding}
            concedeDisabled={busy || !!pending || conceding}
            onUndo={() => act({ action: 'undo' })}
            onConcede={() => setConceding(true)}
            clock={game.deadline
              ? <GameClock key={game.serverTime} deadline={game.deadline} serverTime={game.serverTime}
                receivedAt={game.receivedAt} onZero={refreshClock} />
              : game.timerMinutes != null && <span role="timer" aria-label="Time remaining">{game.timerMinutes}:00</span>}
          />
        )}
        {!hostedMode && expired && !configuring && <Button variant="primary" onClick={() => setConfiguring(true)}>New deal</Button>}
      </div>}

      {hostedMode && (!game || active) && <div className="actions my-3">
        <Button asChild><a href={`#${hostedMode}`}>{challengeGameId ? 'Solo Challenges' : 'Ranked standings'}</a></Button>
        {!game && isFetching && <p role="status">Loading your run…</p>}
        {!game && error && !expired && <Button onClick={() => void refetch()}>Retry {challengeGameId ? 'challenge' : 'ranked run'}</Button>}
      </div>}
      {showSetup && (
        <div className="setup-shell"><Card asChild className="setup-panel"><section aria-labelledby="deal-setup-heading">
          <div className="setup-panel-heading"><h2 id="deal-setup-heading">Set up a deal</h2><p>Play at your own pace or race against the clock.</p></div>
          {!configuring && id && isFetching ? <p role="status">Loading your deal…</p> : (
            <GameSetup disabled={busy} onStart={start} />
          )}
          {!configuring && id && error && <div className="setup-actions">
            <Button disabled={busy} onClick={() => void refetch()}>Retry saved deal</Button>
          </div>}
        </section></Card></div>
      )}

      {conceding && active && (
        <ConcessionPrompt message={game?.dailyPractice ? 'End this practice deal?' : 'Concede this deal? It will count as a loss.'}
          disabled={busy || !!pending} onConfirm={() => act({ action: 'concede' })} onCancel={() => setConceding(false)} />
      )}

      {pending && !busy && <div className="game-retry actions"><p role="alert">{message?.text}</p><Button onClick={() => send(pending)}>Retry move</Button></div>}
      {game && !expired && !configuring && (
        <>
          {game.outcome !== 'inProgress' && <GameResult
            message={game.outcome === 'won' ? (game.challenge ? 'Challenge cleared.' : 'You won this deal.') : game.timedOut ? 'Time ran out.' : 'You conceded this deal.'}
            next={hostedMode ? { href: `#${hostedMode}`, label: challengeGameId ? 'Solo Challenges' : 'Ranked standings' }
              : { onClick: () => setConfiguring(true), label: 'New deal' }}
            results={challengeGameId ? { href: '#achievements', label: 'Achievements' } :
              { href: `#history?view=${hostedMode ?? 'solo'}-history`, label: 'View game history' }}
          />}
          {game.outcome === 'won' && game.id === wonGameId && <BadgeEarnedNotice accountId={accountId} gameId={game.id} />}
          <Board key={game.id} version={game.version} game={game} allowRecycle={game.challenge?.allowRecycle}
            disabled={busy || !!pending || !active || conceding} onAction={act} />
        </>
      )}

      <p className={showSetup ? "feedback setup-shell" : "feedback"} role={message?.blocking || expired ? 'alert' : 'status'}
        data-tone={message && !message.blocking ? 'warning' : undefined}>
        {busy && active ? 'Sending move…' : pending ? '' : message?.text ?? (expired ? 'This saved deal is unavailable. Start a new deal to play again.' : '')}
      </p>
    </main>
  )
}
