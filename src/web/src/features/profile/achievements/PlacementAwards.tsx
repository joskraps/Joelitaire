import { Card } from '@/components/ui/card'
import { EmptyState, LoadingState, RetryState } from '@/components/ui/content-state'
import { useGetPlacementAwardsQuery } from './achievementsApi'
import { MedalArt, medalNames } from './MedalArt'

const modeNames = {
  'daily-solo': 'Daily Solo',
  'weekly-solo': 'Weekly Solo',
  'ranked-race': 'Ranked Race',
}

const dateLabel = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeZone: 'UTC' })

export function PlacementAwards({ accountId }: { accountId: string }) {
  const { currentData: awards, isError, refetch } = useGetPlacementAwardsQuery(accountId, {
    refetchOnMountOrArgChange: true,
  })

  return (
    <section aria-labelledby="placement-awards-heading" className="account-section">
      <h2 id="placement-awards-heading">Leaderboard awards</h2>
      {isError && <RetryState message="Could not load leaderboard awards." action="Retry leaderboard awards" onRetry={() => void refetch()} />}
      {!awards && !isError && <LoadingState message="Loading leaderboard awards…" />}
      {awards?.length === 0 && <EmptyState>No leaderboard medals yet. Place in the top three of a final Daily Solo, Weekly Solo, or Ranked Race leaderboard to earn one.</EmptyState>}
      {!!awards?.length && <ul className="account-card-grid">
        {awards.map(({ mode, periodStart, rank }) => <Card asChild key={mode + periodStart} className="medal-card">
          <li>
            <MedalArt rank={rank} className="size-10 shrink-0" />
            <div className="min-w-0">
              <h3>{medalNames[rank]} · {modeNames[mode]}</h3>
              <p>{mode === 'daily-solo' ? 'Day of' : 'Week of'} {dateLabel.format(new Date(periodStart))} UTC</p>
            </div>
          </li>
        </Card>)}
      </ul>}
    </section>
  )
}
