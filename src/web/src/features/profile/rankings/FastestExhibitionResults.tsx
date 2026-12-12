import { Button } from '@/components/ui/button'
import { useFastestExhibitionResultsQuery } from './fastestExhibitionApi'
import { configuration, elapsed } from '../exhibitionFormatting'

const dateFormat = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' })

export function FastestExhibitionResults({ accountId, human }: { accountId: string; human: boolean }) {
  const fastest = useFastestExhibitionResultsQuery({ accountId, human }, { refetchOnMountOrArgChange: true })

  return (
    <section className="history-results" aria-label={human ? 'Player Exhibition fastest times' : 'Bot Exhibition fastest times'}>
      <h2>{human ? 'Player' : 'Bot'} Exhibition fastest times</h2>
      {fastest.isError ? <Button onClick={() => void fastest.refetch()}>Retry fastest times</Button>
        : !fastest.currentData ? <p role="status">Loading fastest times…</p>
        : fastest.currentData.length === 0 ? <p>No completed runs yet.</p>
        : fastest.currentData.map((group) => {
          const label = configuration(group.drawCount, group.countdownMinutes, group.guaranteedSolvable, group.difficulty)
          return <details className="score-configuration" key={label}>
            <summary>{label}</summary>
            <ol>{group.times.map((time) => <li key={time.id}>{elapsed(time.playerMilliseconds)} · {dateFormat.format(new Date(time.completedAt))}</li>)}</ol>
          </details>
        })}
    </section>
  )
}
