import { useState } from 'react'
import { Button } from '@/components/ui/button'
import { Table } from '@/components/ui/table'
import { useCoopHistoryQuery } from './coopApi'

const labels = { won: 'Win', lost: 'Loss', draw: 'Draw', abandoned: 'Abandoned' }

export function CoopHistory({ accountId, competitive = false }: { accountId: string; competitive?: boolean }) {
  const [page, setPage] = useState(1)
  const { currentData, isError, refetch } = useCoopHistoryQuery({ accountId, page, competitive }, { refetchOnMountOrArgChange: true })
  const title = competitive ? 'Shared-board competition' : 'Private co-op'
  return <section className="history-results" aria-label={title + ' history'}>
    <h2>{title}</h2>
    {isError ? <Button onClick={() => void refetch()}>Retry history</Button> :
      !currentData ? <p role="status">Loading {competitive ? 'competition' : 'co-op'} history…</p> : currentData.games.length === 0 ? <p>No completed {competitive ? 'competition' : 'co-op'} games yet.</p> :
        <>
          <Table><thead><tr><th>Completed</th><th>Result</th>{competitive && <><th>You</th><th>Opponent</th><th>Decided by</th></>}</tr></thead>
            <tbody>{currentData.games.map(game => <tr key={game.id}><td>{new Date(game.completedAt).toLocaleDateString()}</td>
              <td>{labels[game.outcome]}</td>{competitive && <><td>{game.yourScore}</td><td>{game.opponentScore}</td><td>{game.decidedBy}</td></>}</tr>)}</tbody>
          </Table>
          <div className="actions"><Button disabled={page === 1} onClick={() => setPage(page - 1)}>Previous page</Button>
            <span>Page {page}</span><Button disabled={!currentData.hasMore} onClick={() => setPage(page + 1)}>Next page</Button></div>
        </>}
  </section>
}
