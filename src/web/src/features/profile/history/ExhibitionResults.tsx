import { EmptyState, LoadingState, RetryState } from '@/components/ui/content-state'
import { HistoryPagination } from '@/components/ui/history-pagination'
import { StatusLabel } from '@/components/ui/status-label'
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
      {history.isError ? <RetryState message={`Could not load ${kind} history.`} action={`Retry ${kind} history`} onRetry={() => void history.refetch()} />
        : !history.currentData ? <LoadingState message={`Loading ${kind} history…`} />
        : <>
          {history.currentData.games.length === 0 ? <EmptyState>{page > 1 ? 'No results on this page.' : `No finished ${kind} races yet.`}</EmptyState> :
          <Table aria-label={human ? 'Player race history' : 'Bot race history'}>
            <thead><tr><th scope="col">Finished</th><th scope="col">Configuration</th><th scope="col">Result</th><th scope="col">Your run</th><th scope="col">{human ? 'Opponent run' : 'Bot run'}</th></tr></thead>
            <tbody>{history.currentData.games.map((game) => <tr key={game.id}>
              <td>{dateFormat.format(new Date(game.completedAt))}</td>
              <td>{configuration(game.drawCount, game.countdownMinutes, game.guaranteedSolvable, game.difficulty)}</td>
              <td><StatusLabel tone={game.winner === 'draw' ? 'neutral' : game.winner === 'player' ? 'positive' : 'destructive'}>{game.winner === 'draw' ? 'Draw' : game.winner === 'player' ? 'Win' : 'Loss'} · {game.decidedBy}</StatusLabel></td>
              <td>{scoreLabel(game.playerScore)} · {statusLabels[game.playerStatus]} · {elapsed(game.playerMilliseconds)}</td>
              <td>{game.opponent && <strong>{game.opponent} · </strong>}{scoreLabel(game.opponentScore ?? game.botScore)} · {statusLabels[game.opponentStatus ?? game.botStatus ?? '']} · {elapsed(game.opponentMilliseconds ?? game.botMilliseconds ?? 0)}</td>
            </tr>)}</tbody>
          </Table>}
          {(history.currentData.games.length > 0 || page > 1 || history.currentData.hasMore) && <HistoryPagination page={page} hasNext={history.currentData.hasMore} onChange={setPage}
            name={`${kind} race history pagination`} previous={`Previous ${kind} history page`} next={`Next ${kind} history page`} />}
        </>}
    </section>
  )
}
