import { EmptyState, LoadingState, RetryState } from '@/components/ui/content-state'
import { HistoryPagination } from '@/components/ui/history-pagination'
import { StatusLabel } from '@/components/ui/status-label'
import { Table } from '@/components/ui/table'
import { useState } from 'react'
import { useWeeklyHistoryQuery } from './weeklyApi'

export function WeeklyHistory({ accountId, daily = false }: { accountId: string; daily?: boolean }) {
  const [page, setPage] = useState(1)
  const { currentData, isError, refetch } = useWeeklyHistoryQuery({ accountId, page, daily }, { refetchOnMountOrArgChange: true })
  const name = daily ? 'Daily Solo' : 'Weekly Solo'
  return <section className="history-results" aria-label={name + ' history'}>
    <h2>{name}</h2>
    {isError ? <RetryState message={`Could not load ${name} history.`} action={`Retry ${name} history`} onRetry={() => void refetch()} />
      : !currentData ? <LoadingState message="Loading ranked history…" /> : <>
        {!currentData.games.length ? <EmptyState>{page > 1 ? 'No results on this page.' : 'No finished ranked runs yet.'}</EmptyState> : <Table aria-label={name + ' results'}>
          <thead><tr><th scope="col">{daily ? 'Day' : 'Week'} (UTC)</th><th scope="col">Completed</th><th scope="col">Result</th>{daily && <th scope="col" className="history-number">Attempt</th>}<th scope="col" className="history-number">Score</th></tr></thead>
          <tbody>{currentData.games.map(game => <tr key={game.id}>
            <td>{game.rankedPeriodStart.slice(0, 10)}</td><td>{new Date(game.completedAt).toLocaleDateString()}</td>
            <td><StatusLabel tone={game.outcome === 'won' ? 'positive' : game.outcome === 'void' ? 'neutral' : 'destructive'}>{game.outcome === 'void' ? 'Void' : game.outcome === 'won' ? 'Completed' : game.timedOut ? 'Timed out' : 'Conceded'}</StatusLabel></td>
            {daily && <td className="history-number">{game.dailyAttempt ?? 1}</td>}<td className="history-number">{game.score ?? '—'}</td>
          </tr>)}</tbody>
        </Table>}
        {(currentData.games.length > 0 || page > 1 || currentData.hasMore) && <HistoryPagination page={page} hasNext={currentData.hasMore} onChange={setPage} />}
      </>}
  </section>
}
