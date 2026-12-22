import { useNavigate } from 'react-router'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { PageHeading } from '@/components/ui/page-heading'
import { Table } from '@/components/ui/table'
import { PeriodNavigation, StandingsPagination } from '@/components/ui/standings-navigation'
import { Skeleton } from '@/components/ui/skeleton'
import { useState } from 'react'
import type { ModeAvailability } from '../../home/modesApi'
import { Solo } from '../Solo'
import { useStartWeeklyMutation, useWeeklyOverviewQuery } from './weeklyApi'

export function WeeklySolo({ accountId, route, mode, daily = false }: { accountId: string; route: string; mode?: ModeAvailability; daily?: boolean }) {
  const title = daily ? 'Daily Solo' : 'Weekly Solo'
  if (!mode?.playable) {
    return <main className="page-shell"><PageHeading title={title} centered /><p role="status">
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
      <PageHeading title={title} description="Draw One · 10-minute countdown · Verified solvable deal" centered />
      <div className="setup-shell">
        {isError ? <Card className="setup-panel setup-actions">
          <p role="alert">Could not load {title}.</p>
          <Button onClick={() => void refetch()}>Retry</Button>
        </Card> : !overview ? <Card className="setup-panel mode-loading" role="status">
          <p>Loading {title}…</p>
          <Skeleton className="h-5 w-2/3 mx-auto" />
          <Skeleton className="h-11 w-full" />
        </Card> : <>
          <Card asChild className="setup-panel">
            <section aria-label="Ranked run setup">
              <div className="setup-panel-heading">
                <h2>Your ranked run</h2>
                <p>{attemptsLabel} · Resets {new Date(overview.resetAt).toLocaleString()}</p>
              </div>
              <div className="setup-actions">
                {overview.activeGameId ? <Button asChild><a href={`#${overview.activeIsDaily ? 'daily' : 'weekly'}/${overview.activeGameId}`}>Resume ranked run</a></Button>
                  : <Button variant="primary" disabled={!overview.attemptsRemaining || isLoading} onClick={() => void begin()}>{isLoading ? 'Starting run…' : 'Start ranked run'}</Button>}
                {startError && <p role="alert">Could not start a ranked run. Check your remaining attempts and try again.</p>}
              </div>
            </section>
          </Card>
          <Card asChild className="setup-panel standings-panel">
            <section aria-label={daily ? 'Daily standings' : 'Weekly standings'}>
              <h2>{daily ? 'Daily' : 'Weekly'} standings</h2>
              <PeriodNavigation unit={daily ? 'day' : 'week'} label={`${daily ? 'Day of' : 'Week of'} ${overview.week.slice(0, 10)} UTC`}
                current={!week} onChange={changeWeek} />
              {own && <p className="standings-own">Your rank {own.rank} · Best score {own.score}</p>}
              {standings.length ? <Table>
                <thead><tr><th scope="col">Rank</th><th scope="col">Player</th><th scope="col">Best score</th></tr></thead>
                <tbody>{standings.map((row, index) => <tr key={index} data-current-player={row.isYou}>
                  <td>{row.rank}</td><td>{row.displayName}{row.isYou && ' (you)'}</td><td>{row.score}</td>
                </tr>)}</tbody>
              </Table> : <p className="standings-empty">No ranked results on this page.</p>}
              <StandingsPagination page={page} hasNext={standings.length >= 20} onChange={setPage} />
            </section>
          </Card>
        </>}
      </div>
    </main>
  )
}
