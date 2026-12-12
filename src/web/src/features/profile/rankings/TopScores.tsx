import { Button } from '@/components/ui/button'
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
      {isError ? (
        <div className="actions">
          <p role="alert">Could not load top scores.</p>
          <Button onClick={() => void refetch()}>Retry top scores</Button>
        </div>
      ) : !modes ? <p role="status">Loading top scores…</p> : modes.length === 0 ? (
        <p>No scored games yet.</p>
      ) : modes.map(({ mode, configurations }) => (
        <div key={mode}>
          <h3>{modeLabels[mode] ?? mode}</h3>
          {configurations.map(({ drawCount, timed, timerMinutes, scores }) => {
            const label = `Draw ${drawCount === 1 ? 'one' : 'three'} · ${timerLabel(timed, timerMinutes)}`
            return (
              <details key={label} className="score-configuration">
                <summary>{label} · Best {scores[0].score}</summary>
                <Table aria-label={label}>
                  <thead><tr><th scope="col">Rank</th><th scope="col">Score</th><th scope="col">Result</th><th scope="col">Completed</th></tr></thead>
                  <tbody>
                    {scores.map((game, index) => (
                      <tr key={game.id}>
                        <td>{index + 1}</td>
                        <td>{game.score}</td>
                        <td>{game.outcome === 'won' ? 'Win' : game.timedOut ? 'Loss · time expired' : 'Loss'}</td>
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
