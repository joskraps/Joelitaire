import { EmptyState, LoadingState, RetryState } from '@/components/ui/content-state'
import { StatusLabel } from '@/components/ui/status-label'
import { Table } from '@/components/ui/table'
import { useGetTopScoresQuery } from './topScoresApi'

const modeLabels: Record<string, string> = { singlePlayer: 'Single Player' }
const dateFormat = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' })

function timerLabel(timed: boolean, minutes: number | null) {
  if (!timed) return 'Untimed'
  if (minutes === null) return 'Timed (duration unavailable)'
  return minutes === 1 ? '1 minute' : `${minutes} minutes`
}

export function TopScores({ accountId }: { accountId: string }) {
  const { currentData: modes, isError, refetch } = useGetTopScoresQuery(
    accountId, { refetchOnMountOrArgChange: true },
  )

  return (
    <section className="history-results" aria-labelledby="top-scores-title">
      <h2 id="top-scores-title">Top 10 scores</h2>
      {isError ? <RetryState message="Could not load top scores." action="Retry top scores" onRetry={() => void refetch()} />
      : !modes ? <LoadingState message="Loading top scores…" /> : modes.length === 0 ? <EmptyState>No scored games yet.</EmptyState> : modes.map(({ mode, configurations }) => (
        <div key={mode}>
          <h3>{modeLabels[mode] ?? mode}</h3>
          {configurations.map(({ drawCount, timed, timerMinutes, scores }) => {
            const label = `Draw ${drawCount === 1 ? 'one' : 'three'} · ${timerLabel(timed, timerMinutes)}`
            return (
              <details key={label} className="score-configuration">
                <summary>{label} · Best {scores[0].score}</summary>
                <Table aria-label={label}>
                  <thead><tr><th scope="col" className="history-number">Rank</th><th scope="col" className="history-number">Score</th><th scope="col">Result</th><th scope="col">Completed</th></tr></thead>
                  <tbody>
                    {scores.map((game, index) => (
                      <tr key={game.id}>
                        <td className="history-number">{index + 1}</td>
                        <td className="history-number">{game.score}</td>
                        <td><StatusLabel tone={game.outcome === 'won' ? 'positive' : 'destructive'}>{game.outcome === 'won' ? 'Win' : game.timedOut ? 'Loss · time expired' : 'Loss'}</StatusLabel></td>
                        <td>{game.completedAt ? <time dateTime={game.completedAt}>
                          {dateFormat.format(new Date(game.completedAt))}
                        </time> : 'Date unavailable'}</td>
                      </tr>
                    ))}
                  </tbody>
                </Table>
              </details>
            )
          })}
        </div>
      ))}
    </section>
  )
}
