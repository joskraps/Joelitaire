import { useState } from 'react'
import { EmptyState, LoadingState, RetryState } from '@/components/ui/content-state'
import { HistoryPagination } from '@/components/ui/history-pagination'
import { StatusLabel } from '@/components/ui/status-label'
import { Table } from '@/components/ui/table'
import { useCoopHistoryQuery } from './coopApi'

const labels = { won: 'Win', lost: 'Loss', draw: 'Draw', abandoned: 'Abandoned' }

export function CoopHistory({ accountId, competitive = false }: { accountId: string; competitive?: boolean }) {
  const [page, setPage] = useState(1)
  const { currentData, isError, refetch } = useCoopHistoryQuery({ accountId, page, competitive }, { refetchOnMountOrArgChange: true })
  const title = competitive ? 'Shared-board competition' : 'Private co-op'
  return <section className="history-results" aria-label={title + ' history'}>
    <h2>{title}</h2>
    {isError ? <RetryState message="Could not load history." action="Retry history" onRetry={() => void refetch()} />
      : !currentData ? <LoadingState message={`Loading ${competitive ? 'competition' : 'co-op'} history…`} /> : <>
        {currentData.games.length === 0 ? <EmptyState>{page > 1 ? 'No results on this page.' : `No completed ${competitive ? 'competition' : 'co-op'} games yet.`}</EmptyState> :
          <Table aria-label={title + ' results'}><thead><tr><th scope="col">Completed</th><th scope="col">Result</th>{competitive && <>
            <th scope="col" className="history-number">You</th><th scope="col" className="history-number">Opponent</th><th scope="col">Decided by</th></>}</tr></thead>
            <tbody>{currentData.games.map(game => <tr key={game.id}><td>{new Date(game.completedAt).toLocaleDateString()}</td>
              <td><StatusLabel tone={game.outcome === 'won' ? 'positive' : game.outcome === 'lost' ? 'destructive' : 'neutral'}>{labels[game.outcome]}</StatusLabel></td>
              {competitive && <><td className="history-number">{game.yourScore}</td><td className="history-number">{game.opponentScore}</td><td>{game.decidedBy}</td></>}</tr>)}</tbody>
          </Table>}
        {(currentData.games.length > 0 || page > 1 || currentData.hasMore) && <HistoryPagination page={page} hasNext={currentData.hasMore} onChange={setPage} />}
      </>}
  </section>
}
