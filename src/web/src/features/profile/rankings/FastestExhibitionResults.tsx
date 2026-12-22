import { EmptyState, LoadingState, RetryState } from '@/components/ui/content-state'
import { useFastestExhibitionResultsQuery } from './fastestExhibitionApi'
import { configuration, elapsed } from '../exhibitionFormatting'

const dateFormat = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' })

export function FastestExhibitionResults({ accountId, human }: { accountId: string; human: boolean }) {
  const fastest = useFastestExhibitionResultsQuery({ accountId, human }, { refetchOnMountOrArgChange: true })

  return (
    <section className="history-results" aria-label={human ? 'Player Exhibition fastest times' : 'Bot Exhibition fastest times'}>
      <h2>{human ? 'Player' : 'Bot'} Exhibition fastest times</h2>
      {fastest.isError ? <RetryState message="Could not load fastest times." action="Retry fastest times" onRetry={() => void fastest.refetch()} />
        : !fastest.currentData ? <LoadingState message="Loading fastest times…" />
        : fastest.currentData.length === 0 ? <EmptyState>No completed runs yet.</EmptyState>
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
