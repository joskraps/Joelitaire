import { AccountPage } from '@/app/AccountPage'
import { Card } from '@/components/ui/card'
import { EmptyState, LoadingState, RetryState } from '@/components/ui/content-state'
import { StatusLabel } from '@/components/ui/status-label'
import { PlacementAwards } from './PlacementAwards'
import { BadgeArt } from './BadgeArt'
import { useGetAchievementsQuery } from './achievementsApi'

const dateLabel = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' })

export function Achievements({ accountId }: { accountId: string }) {
  const { currentData: badges, isError, refetch } = useGetAchievementsQuery(accountId, {
    refetchOnMountOrArgChange: true,
  })
  const earned = badges?.filter(badge => badge.earnedGameId).length ?? 0

  return (
    <AccountPage title="Achievements" description="Track your badge collection and leaderboard awards.">
      <PlacementAwards accountId={accountId} />
      <section className="account-section" aria-labelledby="badge-collection-heading">
        <h2 id="badge-collection-heading">Badge collection</h2>
        {isError && <RetryState message="Could not load achievements." action="Retry achievements" onRetry={() => void refetch()} />}
        {!badges && !isError && <LoadingState message="Loading achievements…" />}
        {badges && <>
          <Card className="collection-summary">
            <strong>{earned} of {badges.length} earned</strong>
            {badges.length > 0 && <progress aria-label="Achievements earned" max={badges.length} value={earned} />}
          </Card>
          {badges.length === 0 ? <EmptyState>No badges available.</EmptyState> : <div className="account-card-grid">
            {badges.map(badge => (
              <Card key={badge.id} asChild className="account-card badge-card">
                <article aria-label={badge.name} data-earned={Boolean(badge.earnedGameId)}>
                  <BadgeArt id={badge.id} className={badge.earnedGameId ? 'size-16 shrink-0' : 'size-16 shrink-0 opacity-40 grayscale'} />
                  <h3>{badge.name}</h3>
                  <p className="badge-rule">{badge.rule}</p>
                  <div className="badge-progress">
                    {badge.earnedGameId
                      ? <p><StatusLabel tone="positive">{badge.earnedAt ? `Earned ${dateLabel.format(new Date(badge.earnedAt))}` : 'Earned from history'}</StatusLabel></p>
                      : <>
                        <p><StatusLabel>{badge.progress} / {badge.goal} · Locked</StatusLabel></p>
                        <progress aria-label={`${badge.name} progress`} max={badge.goal} value={badge.progress} />
                      </>}
                  </div>
                </article>
              </Card>
            ))}
          </div>}
        </>}
      </section>
    </AccountPage>
  )
}
