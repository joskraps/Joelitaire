import { AccountPage } from '@/app/AccountPage'
import { Card } from '@/components/ui/card'
import { EmptyState, LoadingState, RetryState } from '@/components/ui/content-state'
import { StatusLabel } from '@/components/ui/status-label'
import { PlacementAwards } from './PlacementAwards'
import { BadgeArt } from './BadgeArt'
import { useGetAchievementsQuery } from './achievementsApi'
import type { Badge } from './achievementsApi'

const dateLabel = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' })

function BadgeCard({ badge }: { badge: Badge }) {
  return <Card asChild className="account-card badge-card">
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
}

export function Achievements({ accountId }: { accountId: string }) {
  const { currentData: badges, isError, refetch } = useGetAchievementsQuery(accountId, {
    refetchOnMountOrArgChange: true,
  })
  const earned = badges?.filter(badge => badge.earnedGameId) ?? []
  const locked = (badges?.filter(badge => !badge.earnedGameId) ?? [])
    .sort((first, second) => second.progress / second.goal - first.progress / first.goal)
  const upcoming = locked.slice(0, 3)
  const otherBadges = locked.slice(3)

  return (
    <AccountPage title="Achievements" description="Track your badge collection and leaderboard awards.">
      <section className="account-section" aria-labelledby="badge-collection-heading">
        <h2 id="badge-collection-heading">Badge collection</h2>
        {isError && <RetryState message="Could not load achievements." action="Retry achievements" onRetry={() => void refetch()} />}
        {!badges && !isError && <LoadingState message="Loading achievements…" />}
        {badges && <>
          <Card className="collection-summary">
            <strong>{earned.length} of {badges.length} earned</strong>
            {badges.length > 0 && <progress aria-label="Achievements earned" max={badges.length} value={earned.length} />}
          </Card>
          {badges.length === 0 && <EmptyState>No badges available.</EmptyState>}
          {earned.length > 0 && <section className="account-section">
            <h3>Earned badges</h3>
            <div className="account-card-grid">{earned.map(badge => <BadgeCard key={badge.id} badge={badge} />)}</div>
          </section>}
          {upcoming.length > 0 && <section className="account-section">
            <h3>Next milestones</h3>
            <div className="account-card-grid">{upcoming.map(badge => <BadgeCard key={badge.id} badge={badge} />)}</div>
          </section>}
          {otherBadges.length > 0 && <details className="badge-collection-details">
            <summary>Show all badges</summary>
            <div className="account-card-grid">{otherBadges.map(badge => <BadgeCard key={badge.id} badge={badge} />)}</div>
          </details>}
        </>}
      </section>
      <PlacementAwards accountId={accountId} />
    </AccountPage>
  )
}
