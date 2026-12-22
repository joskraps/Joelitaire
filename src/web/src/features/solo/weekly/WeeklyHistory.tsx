import { Button } from '@/components/ui/button'
import { Table } from '@/components/ui/table'
import { useState } from 'react'
import { useWeeklyHistoryQuery } from './weeklyApi'

export function WeeklyHistory({ accountId, daily = false }: { accountId: string; daily?: boolean }) {
  const [page, setPage] = useState(1)
  const { currentData, isError, refetch } = useWeeklyHistoryQuery({ accountId, page, daily }, { refetchOnMountOrArgChange: true })
  const name = daily ? 'Daily Solo' : 'Weekly Solo'
  return <section className="history-results" aria-label={name + ' history'}>
    <h2>{name}</h2>
    {isError ? <Button onClick={() => void refetch()}>Retry {name} history</Button>
      : !currentData ? <p role="status">Loading ranked history…</p>
      : !currentData.games.length ? <p>No finished ranked runs yet.</p> : <>
        <Table>
          <thead><tr><th>{daily ? 'Day' : 'Week'} (UTC)</th><th>Completed</th><th>Result</th>{daily && <th>Attempt</th>}<th>Score</th></tr></thead>
          <tbody>{currentData.games.map(game => <tr key={game.id}>
            <td>{game.rankedPeriodStart.slice(0, 10)}</td><td>{new Date(game.completedAt).toLocaleDateString()}</td>
            <td>{game.outcome === 'void' ? 'Void' : game.outcome === 'won' ? 'Completed' : game.timedOut ? 'Timed out' : 'Conceded'}</td>
            {daily && <td>{game.dailyAttempt ?? 1}</td>}<td>{game.score ?? '—'}</td>
          </tr>)}</tbody>
        </Table>
        <div className="actions my-3">
          <Button disabled={page === 1} onClick={() => setPage(page - 1)}>Previous page</Button>
          <Button disabled={!currentData.hasMore} onClick={() => setPage(page + 1)}>Next page</Button>
        </div>
      </>}
  </section>
}
