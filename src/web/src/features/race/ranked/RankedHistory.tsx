import { Button } from '@/components/ui/button'
import { Table } from '@/components/ui/table'
import { useState } from 'react'
import { useRankedHistoryQuery } from './rankedApi'

export function RankedHistory({ accountId }: { accountId: string }) {
  const [page, setPage] = useState(1)
  const { currentData, isError, refetch } = useRankedHistoryQuery({ accountId, page }, { refetchOnMountOrArgChange: true })
  return <section className="history-results" aria-label="Ranked Race history">
    <h2>Ranked Race</h2>
    {isError ? <Button onClick={() => void refetch()}>Retry ranked history</Button>
      : !currentData ? <p role="status">Loading ranked history…</p>
      : !currentData.games.length ? <p>No finished ranked races yet.</p> : <>
        <Table>
          <thead><tr><th>Started</th><th>Result</th><th>Score</th></tr></thead>
          <tbody>{currentData.games.map(game => <tr key={game.id}>
            <td>{new Date(game.startsAt).toLocaleString()}</td><td className="capitalize">{game.result}</td><td>{game.score ?? '—'}</td>
          </tr>)}</tbody>
        </Table>
        <div className="actions my-3">
          <Button disabled={page === 1} onClick={() => setPage(page - 1)}>Previous page</Button>
          <Button disabled={!currentData.hasMore} onClick={() => setPage(page + 1)}>Next page</Button>
        </div>
      </>}
  </section>
}
