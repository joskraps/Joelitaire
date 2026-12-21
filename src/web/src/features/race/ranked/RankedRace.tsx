import { hasHttpStatus } from '@/app/request'
import { useNavigate } from 'react-router'
import { Button } from '@/components/ui/button'
import { Table } from '@/components/ui/table'
import { useEffect, useState } from 'react'
import type { ModeAvailability } from '../../home/modesApi'
import { ExhibitionPlay } from '../ExhibitionPlay'
import { useChangeRankedQueueMutation, useRankedQueueQuery, useRankedStandingsQuery } from './rankedApi'

export function RankedRace({ accountId, route, mode }: { accountId: string; route: string; mode?: ModeAvailability }) {
  if (!mode?.playable) return <main className="page-shell"><h1>Ranked Race</h1><p>Ranked Race is currently unavailable.</p></main>
  const id = /^#ranked\/([a-f0-9-]+)$/i.exec(route)?.[1]
  return id ? <ExhibitionPlay key={id} id={id} human ranked /> : <RankedLobby accountId={accountId} />
}

function RankedLobby({ accountId }: { accountId: string }) {
  const navigate = useNavigate()
  const { currentData: queue, isError, isFetching, requestId, refetch } = useRankedQueueQuery(accountId, { pollingInterval: 1000, refetchOnMountOrArgChange: true })
  const [cachedRequestId] = useState(requestId)
  const [change, { isLoading, error: changeError }] = useChangeRankedQueueMutation()

  useEffect(() => {
    // A completed match can remain in the cache until the lobby checks the queue again.
    if (requestId !== cachedRequestId && !isFetching && !isError && queue?.status === 'match' && queue.matchId) void navigate(`/ranked/${queue.matchId}`)
  }, [queue, isFetching, isError, requestId, cachedRequestId, navigate])

  async function update(action: 'join' | 'leave' | 'accept' | 'decline') {
    try {
      const result = await change({ action, ...(queue?.offerId && { offerId: queue.offerId }) }).unwrap()
      if (result.matchId) void navigate(`/ranked/${result.matchId}`)
    } catch {
      void refetch()
    }
  }

  return <main className="page-shell">
    <h1>Ranked Race</h1>
    <p className="help">Draw One · 10-minute countdown · Verified solvable deal</p>
    {isError && <p role="alert">Could not load the queue.</p>}
    {changeError && <p role="alert">{hasHttpStatus(changeError, 429) ? 'Too many queue requests. Wait a moment and try again.' : 'Could not update the queue. Try again.'}</p>}
    {queue?.status === 'cooldown' && <p role="status">Ready check cooldown. You can join again {queue.retryAt ? `at ${new Date(queue.retryAt).toLocaleTimeString()}` : 'shortly'}.</p>}
    {queue?.status === 'idle' && <Button variant="primary" disabled={isLoading} onClick={() => void update('join')}>Join ranked queue</Button>}
    {queue?.status === 'waiting' && <div className="actions"><p role="status">Waiting for an eligible opponent…</p>
      <Button disabled={isLoading} onClick={() => void update('leave')}>Leave queue</Button>
    </div>}
    {queue?.status === 'ready' && <div className="actions">
      <p role="status">{queue.accepted ? 'Waiting for opponent to accept.' : 'Match found. Accept within 30 seconds.'}</p>
      <Button variant="primary" disabled={isLoading || queue.accepted} onClick={() => void update('accept')}>Accept match</Button>
      <Button disabled={isLoading} onClick={() => void update('decline')}>Decline match</Button>
    </div>}
    <RankedStandings accountId={accountId} />
  </main>
}

function RankedStandings({ accountId }: { accountId: string }) {
  const [week, setWeek] = useState<string>()
  const [page, setPage] = useState(1)
  const { currentData: ladder, isError, refetch } = useRankedStandingsQuery({ accountId, week, page }, { refetchOnMountOrArgChange: true, pollingInterval: 15_000 })
  const rows = ladder?.standings.filter(row => row.inPage) ?? []
  const own = ladder?.standings.find(row => row.isYou)
  function moveWeek(delta: number) {
    if (!ladder) return
    const date = new Date(ladder.week)
    date.setUTCDate(date.getUTCDate() + delta * 7)
    const selected = date.toISOString().slice(0, 10)
    setWeek(selected === ladder.currentWeek.slice(0, 10) ? undefined : selected)
    setPage(1)
  }
  return <section className="history-results mt-6" aria-label="Ranked Race standings">
    <h2>Weekly standings</h2>
    {isError ? <Button onClick={() => void refetch()}>Retry standings</Button> : !ladder ? <p role="status">Loading standings…</p> : <>
      <p>Week of {ladder.week.slice(0, 10)} UTC · {ladder.isFinal ? 'Final' : 'In progress'}</p>
      <p>Next reset {new Date(ladder.resetAt).toLocaleString()}</p>
      <div className="actions my-3">
        <Button onClick={() => moveWeek(-1)}>Previous week</Button>
        <Button disabled={!week} onClick={() => moveWeek(1)}>Next week</Button>
      </div>
      {own && <p>Your rank {own.rank} · {own.points} points</p>}
      {rows.length ? <Table>
        <thead><tr><th>Rank</th><th>Player</th><th>Points</th><th>Wins</th><th>Draws</th><th>Losses</th></tr></thead>
        <tbody>{rows.map((row, index) => <tr key={index}>
          <td>{row.rank}</td><td>{row.displayName}{row.isYou && ' (you)'}</td><td>{row.points}</td>
          <td>{row.wins}</td><td>{row.draws}</td><td>{row.losses}</td>
        </tr>)}</tbody>
      </Table> : <p>No ranked results on this page.</p>}
      <div className="actions my-3">
        <Button disabled={page === 1} onClick={() => setPage(page - 1)}>Previous page</Button>
        <Button disabled={rows.length < 20} onClick={() => setPage(page + 1)}>Next page</Button>
      </div>
    </>}
  </section>
}
