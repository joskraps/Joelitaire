import { Button } from '@/components/ui/button'
import { Table } from '@/components/ui/table'
import { useState } from 'react'
import { useExhibitionResultsQuery } from './exhibitionResultsApi'
import { configuration, elapsed } from '../exhibitionFormatting'

const dateFormat = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' })
const statusLabels: Record<string, string> = {
  completed: 'Completed', opponentCompleted: 'Opponent finished', conceded: 'Conceded', timedOut: 'Timed out',
}
function scoreLabel(score: number | null | undefined) {
  return score == null ? '—' : `${score} pts`
}

export function ExhibitionResults({ accountId, human = false }: { accountId: string; human?: boolean }) {
  const [page, setPage] = useState(1)
  const kind = human ? 'player' : 'bot'
  const history = useExhibitionResultsQuery({ accountId, page, human }, { refetchOnMountOrArgChange: true })
  return (
    <section className="history-results" aria-label={human ? 'Player Exhibition history' : 'Bot Exhibition history'}>
      <h2>Recent {kind} races</h2>
      {history.isError ? <Button onClick={() => void history.refetch()}>Retry {kind} history</Button>
        : !history.currentData ? <p role="status">Loading {kind} history…</p>
        : history.currentData.games.length === 0 ? <p>No finished {kind} races yet.</p>
        : <>
          <Table aria-label={human ? 'Player race history' : 'Bot race history'}>
            <thead><tr><th>Finished</th><th>Configuration</th><th>Result</th><th>Your run</th><th>{human ? 'Opponent run' : 'Bot run'}</th></tr></thead>
            <tbody>{history.currentData.games.map((game) => <tr key={game.id}>
              <td>{dateFormat.format(new Date(game.completedAt))}</td>
              <td>{configuration(game.drawCount, game.countdownMinutes, game.guaranteedSolvable, game.difficulty)}</td>
              <td>{game.winner === 'draw' ? 'Draw' : game.winner === 'player' ? 'Win' : 'Loss'} · {game.decidedBy}</td>
              <td>{scoreLabel(game.playerScore)} · {statusLabels[game.playerStatus]} · {elapsed(game.playerMilliseconds)}</td>
              <td>{game.opponent && <strong>{game.opponent} · </strong>}{scoreLabel(game.opponentScore ?? game.botScore)} · {statusLabels[game.opponentStatus ?? game.botStatus ?? '']} · {elapsed(game.opponentMilliseconds ?? game.botMilliseconds ?? 0)}</td>
            </tr>)}</tbody>
          </Table>
          <div className="actions" aria-label={`${kind} race history pagination`}>
            <Button disabled={page === 1} onClick={() => setPage(page - 1)}>Previous {kind} history page</Button>
            <Button disabled={!history.currentData.hasMore} onClick={() => setPage(page + 1)}>Next {kind} history page</Button>
          </div>
        </>}
    </section>
  )
}
