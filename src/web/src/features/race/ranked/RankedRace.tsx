import { hasHttpStatus } from '@/app/request'
import { useNavigate } from 'react-router'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { PageHeading } from '@/components/ui/page-heading'
import { Table } from '@/components/ui/table'
import { PeriodNavigation, StandingsPagination } from '@/components/ui/standings-navigation'
import { Skeleton } from '@/components/ui/skeleton'
import { useEffect, useState } from 'react'
import type { ModeAvailability } from '../../home/modesApi'
import { ExhibitionPlay } from '../ExhibitionPlay'
import { useChangeRankedQueueMutation, useRankedQueueQuery, useRankedStandingsQuery } from './rankedApi'

function ReadyClock({ readyUntil }: { readyUntil: string }) {
  const [now, setNow] = useState(Date.now)
  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 250)
    return () => window.clearInterval(timer)
  }, [])
  return <span role="timer" aria-label="Time to accept">
    {Math.max(0, Math.ceil((Date.parse(readyUntil) - now) / 1000))} seconds left
  </span>
}

export function RankedRace({ accountId, route, mode }: { accountId: string; route: string; mode?: ModeAvailability }) {
  if (!mode?.playable) return <main className="page-shell"><PageHeading title="Ranked Race" centered /><p>Ranked Race is currently unavailable.</p></main>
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
    <PageHeading title="Ranked Race" description="Draw One · 10-minute countdown · Verified solvable deal" centered />
    <div className="setup-shell"><Card asChild className="setup-panel"><section aria-label="Ranked matchmaking">
    <div className="setup-panel-heading"><h2>Matchmaking</h2><p>Join the queue to find an eligible opponent.</p></div>
    {isError && <div className="setup-actions"><p role="alert">Could not load the queue.</p><Button onClick={() => void refetch()}>Retry queue</Button></div>}
    {!queue && !isError && <p className="setup-status" role="status">Loading queue…</p>}
    {changeError && <p role="alert">{hasHttpStatus(changeError, 429) ? 'Too many queue requests. Wait a moment and try again.' : 'Could not update the queue. Try again.'}</p>}
    {queue?.status === 'cooldown' && <p role="status">Ready check cooldown. You can join again {queue.retryAt ? `at ${new Date(queue.retryAt).toLocaleTimeString()}` : 'shortly'}.</p>}
    {queue?.status === 'idle' && <div className="setup-actions"><Button variant="primary" disabled={isLoading} onClick={() => void update('join')}>{isLoading ? 'Joining queue…' : 'Join ranked queue'}</Button></div>}
    {queue?.status === 'waiting' && <div className="setup-actions"><p role="status">Waiting for an eligible opponent…</p>
      <Button disabled={isLoading} onClick={() => void update('leave')}>Leave queue</Button>
    </div>}
    {queue?.status === 'ready' && <div className="setup-actions">
      <p role="status">{queue.accepted ? 'Waiting for opponent to accept.' : 'Match found.'}</p>
      {!queue.accepted && queue.readyUntil && <ReadyClock key={queue.offerId} readyUntil={queue.readyUntil} />}
      <Button variant="primary" disabled={isLoading || queue.accepted} onClick={() => void update('accept')}>Accept match</Button>
      <Button disabled={isLoading} onClick={() => void update('decline')}>Decline match</Button>
    </div>}
    </section></Card></div>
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
  return <div className="setup-shell mt-4">
    <Card asChild className="setup-panel standings-panel">
      <section aria-label="Ranked Race standings">
        <h2>Weekly standings</h2>
        {isError ? <div className="setup-actions"><p role="alert">Could not load standings.</p><Button onClick={() => void refetch()}>Retry standings</Button></div>
          : !ladder ? <div role="status" className="mode-loading"><p>Loading standings…</p><Skeleton className="h-11 w-full" /></div> : <>
            <PeriodNavigation unit="week" label={`Week of ${ladder.week.slice(0, 10)} UTC · ${ladder.isFinal ? 'Final' : 'In progress'}`}
              current={!week} onChange={moveWeek} />
            <p className="setup-status text-center">Next reset {new Date(ladder.resetAt).toLocaleString()}</p>
            {own && <p className="standings-own">Your rank {own.rank} · {own.points} points</p>}
            {rows.length ? <Table>
              <thead><tr><th scope="col">Rank</th><th scope="col">Player</th><th scope="col">Points</th><th scope="col">Wins</th><th scope="col">Draws</th><th scope="col">Losses</th></tr></thead>
              <tbody>{rows.map((row, index) => <tr key={index} data-current-player={row.isYou}>
                <td>{row.rank}</td><td>{row.displayName}{row.isYou && ' (you)'}</td><td>{row.points}</td>
                <td>{row.wins}</td><td>{row.draws}</td><td>{row.losses}</td>
              </tr>)}</tbody>
            </Table> : <p className="standings-empty">No ranked results on this page.</p>}
            <StandingsPagination page={page} hasNext={rows.length >= 20} onChange={setPage} />
          </>}
      </section>
    </Card>
  </div>
}
