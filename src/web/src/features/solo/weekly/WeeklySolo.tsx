import { useNavigate } from 'react-router'
import { Button } from '@/components/ui/button'
import { Table } from '@/components/ui/table'
import { useState } from 'react'
import type { ModeAvailability } from '../../home/modesApi'
import { Solo } from '../Solo'
import { useStartWeeklyMutation, useWeeklyOverviewQuery } from './weeklyApi'

export function WeeklySolo({ accountId, route, mode, daily = false }: { accountId: string; route: string; mode?: ModeAvailability; daily?: boolean }) {
  const title = daily ? 'Daily Solo' : 'Weekly Solo'
  if (!mode?.playable) {
    return <main className="page-shell"><h1>{title}</h1><p role="status">
      {mode ? `${title} is currently unavailable.` : 'Checking game availability…'}
    </p></main>
  }
  const key = /^#(?:weekly|daily)\/([a-f0-9-]+)$/i.exec(route)?.[1]
  return key ? <Solo key={key} accountId={accountId} weeklyGameId={key} rankedMode={daily ? 'daily' : 'weekly'} /> : <WeeklyOverview key={title} accountId={accountId} daily={daily} title={title} />
}

function WeeklyOverview({ accountId, daily, title }: { accountId: string; daily: boolean; title: string }) {
  const navigate = useNavigate()
  const [week, setWeek] = useState<string>()
  const [page, setPage] = useState(1)
  const { currentData: overview, isError, refetch } = useWeeklyOverviewQuery({ accountId, week, page, daily }, {
    refetchOnMountOrArgChange: true, pollingInterval: 15_000,
  })
  const [start, { isLoading, isError: startError }] = useStartWeeklyMutation()

  async function begin() {
    try {
      const { gameId, isDaily } = await start(daily).unwrap()
      void navigate(`/${(isDaily ?? daily) ? 'daily' : 'weekly'}/${gameId}`)
    } catch {
      void refetch()
    }
  }

  function changeWeek(delta: number) {
    if (!overview) return
    const date = new Date(overview.week)
    date.setUTCDate(date.getUTCDate() + delta * (daily ? 1 : 7))
    setWeek(date.toISOString().slice(0, 10) === overview.currentWeek.slice(0, 10) ? undefined : date.toISOString().slice(0, 10))
    setPage(1)
  }

  const standings = overview?.standings.filter(row => row.inPage) ?? []
  const own = overview?.standings.find(row => row.isYou)
  const remaining = overview?.attemptsRemaining
  const attemptsLabel = daily
    ? remaining === 1 ? '1 attempt remaining' : '0 attempts remaining'
    : `${remaining} of 5 attempts remaining`

  return (
    <main className="page-shell">
      <h1>{title}</h1>
      <p className="help">Draw One · 10-minute countdown · Verified solvable deal</p>
      {isError ? <div className="actions">
        <p role="alert">Could not load {title}.</p>
        <Button onClick={() => void refetch()}>Retry</Button>
      </div> : !overview ? <p role="status">Loading {title}…</p> : <>
        <p>{attemptsLabel} · Resets {new Date(overview.resetAt).toLocaleString()}</p>
        <div className="actions my-3">
          {overview.activeGameId ? <Button asChild><a href={`#${overview.activeIsDaily ? 'daily' : 'weekly'}/${overview.activeGameId}`}>Resume ranked run</a></Button>
            : <Button variant="primary" disabled={!overview.attemptsRemaining || isLoading} onClick={() => void begin()}>Start ranked run</Button>}
        </div>
        {startError && <p role="alert">Could not start a ranked run. Check your remaining attempts and try again.</p>}
        <section className="history-results" aria-label={daily ? 'Daily standings' : 'Weekly standings'}>
          <h2>{daily ? 'Daily' : 'Weekly'} standings</h2>
          <div className="actions my-3">
            <Button onClick={() => changeWeek(-1)}>Previous {daily ? 'day' : 'week'}</Button>
            <span>{daily ? 'Day of' : 'Week of'} {overview.week.slice(0, 10)} UTC</span>
            <Button disabled={!week} onClick={() => changeWeek(1)}>Next {daily ? 'day' : 'week'}</Button>
          </div>
          {own && <p>Your rank {own.rank} · Best score {own.score}</p>}
          {standings.length ? <Table>
            <thead><tr><th>Rank</th><th>Player</th><th>Best score</th></tr></thead>
            <tbody>{standings.map((row, index) => <tr key={index}>
              <td>{row.rank}</td><td>{row.displayName}{row.isYou && ' (you)'}</td><td>{row.score}</td>
            </tr>)}</tbody>
          </Table> : <p>No ranked results on this page.</p>}
          <div className="actions my-3">
            <Button disabled={page === 1} onClick={() => setPage(page - 1)}>Previous page</Button>
            <Button disabled={standings.length < 20} onClick={() => setPage(page + 1)}>Next page</Button>
          </div>
        </section>
      </>}
    </main>
  )
}
