import { PageHeading } from '@/components/ui/page-heading'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { PlacementAwards } from './PlacementAwards'
import { BadgeArt } from './BadgeArt'
import { useGetAchievementsQuery } from './achievementsApi'

const dateLabel = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' })

export function Achievements({ accountId }: { accountId: string }) {
  const { currentData: badges, isError, refetch } = useGetAchievementsQuery(accountId, {
    refetchOnMountOrArgChange: true,
  })

  return (
    <main className="page-shell">
      <PageHeading title="Achievements" />
      <PlacementAwards accountId={accountId} />
      {isError && (
        <div className="actions mt-3">
          <p role="alert">Could not load achievements.</p>
          <Button onClick={() => void refetch()}>Retry achievements</Button>
        </div>
      )}
      {!badges && !isError && <p className="mt-3" role="status">Loading achievements…</p>}
      {badges && (
        <>
          <p className="mt-2 text-muted-foreground">{badges.filter(badge => badge.earnedGameId).length} of {badges.length} earned</p>
          <div className="mode-grid">
            {badges.map(badge => (
              <Card key={badge.id} asChild>
                <article aria-label={badge.name}>
                  <BadgeArt id={badge.id} className={badge.earnedGameId ? 'size-12' : 'size-12 opacity-40 grayscale'} />
                  <h2>{badge.name}</h2>
                  <p className="text-sm text-muted-foreground">{badge.rule}</p>
                  {badge.earnedGameId
                    ? <p className="text-sm">{badge.earnedAt ? `Earned ${dateLabel.format(new Date(badge.earnedAt))}` : 'Earned from history'}</p>
                    : <div className="grid gap-1 text-sm">
                      <p>{badge.progress} / {badge.goal} · Locked</p>
                      <progress className="w-full accent-ring" aria-label={`${badge.name} progress`} max={badge.goal} value={badge.progress} />
                    </div>}
                </article>
              </Card>
            ))}
          </div>
        </>
      )}
    </main>
  )
}
