import { EmptyState, LoadingState, RetryState } from '@/components/ui/content-state'
import { HistoryPagination } from '@/components/ui/history-pagination'
import { StatusLabel } from '@/components/ui/status-label'
import { Table } from '@/components/ui/table'
import { useState } from 'react'
import { useRankedHistoryQuery } from './rankedApi'

export function RankedHistory({ accountId }: { accountId: string }) {
  const [page, setPage] = useState(1)
  const { currentData, isError, refetch } = useRankedHistoryQuery({ accountId, page }, { refetchOnMountOrArgChange: true })
  return <section className="history-results" aria-label="Ranked Race history">
    <h2>Ranked Race</h2>
    {isError ? <RetryState message="Could not load ranked history." action="Retry ranked history" onRetry={() => void refetch()} />
      : !currentData ? <LoadingState message="Loading ranked history…" /> : <>
        {!currentData.games.length ? <EmptyState>{page > 1 ? 'No results on this page.' : 'No finished ranked races yet.'}</EmptyState> : <Table aria-label="Ranked Race results">
          <thead><tr><th scope="col">Started</th><th scope="col">Result</th><th scope="col" className="history-number">Score</th></tr></thead>
          <tbody>{currentData.games.map(game => <tr key={game.id}>
            <td>{new Date(game.startsAt).toLocaleString()}</td><td className="capitalize"><StatusLabel tone={game.result === 'win' ? 'positive' : game.result === 'loss' ? 'destructive' : 'neutral'}>{game.result}</StatusLabel></td><td className="history-number">{game.score ?? '—'}</td>
          </tr>)}</tbody>
        </Table>}
        {(currentData.games.length > 0 || page > 1 || currentData.hasMore) && <HistoryPagination page={page} hasNext={currentData.hasMore} onChange={setPage} />}
      </>}
  </section>
}
