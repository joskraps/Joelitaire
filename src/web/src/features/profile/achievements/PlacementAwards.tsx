import { Button } from '@/components/ui/button'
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
    <section aria-labelledby="placement-awards-heading" className="mt-6">
      <h2 id="placement-awards-heading">Leaderboard awards</h2>
      {isError && (
        <div className="actions mt-3">
          <p role="alert">Could not load leaderboard awards.</p>
          <Button onClick={() => void refetch()}>Retry leaderboard awards</Button>
        </div>
      )}
      {!awards && !isError && <p className="mt-3" role="status">Loading leaderboard awards…</p>}
      {awards?.length === 0 && (
        <p className="mt-2 text-muted-foreground">No leaderboard medals yet. Place in the top three of a final Daily Solo, Weekly Solo, or Ranked Race leaderboard to earn one.</p>
      )}
      {!!awards?.length && (
        <ul className="mode-grid">
          {awards.map(({ mode, periodStart, rank }) => (
            <li key={mode + periodStart} className="flex items-center gap-3 rounded-lg border p-3">
              <MedalArt rank={rank} className="size-8 shrink-0" />
              <div>
                <h3>{medalNames[rank]} · {modeNames[mode]}</h3>
                <p className="text-sm text-muted-foreground">
                  {mode === 'daily-solo' ? 'Day of' : 'Week of'} {dateLabel.format(new Date(periodStart))} UTC
                </p>
              </div>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
