import { useGetAchievementsQuery, useGetPlacementAwardsQuery } from './achievementsApi'
import { BadgeArt } from './BadgeArt'
import { MedalArt, medalNames } from './MedalArt'

const previewLimit = 4

export function EarnedAchievements({ accountId }: { accountId: string }) {
  const { currentData: badges } = useGetAchievementsQuery(accountId)
  const { currentData: medals = [] } = useGetPlacementAwardsQuery(accountId)
  const earned = badges?.filter(badge => badge.earnedGameId) ?? []
  if (!earned.length && !medals.length) return null

  const medalSlots = Math.max(2, previewLimit - earned.length)
  const visibleMedals = medals.slice(0, medalSlots)
  const visibleBadges = earned.slice(0, previewLimit - visibleMedals.length)
  const overflow = earned.length + medals.length - visibleBadges.length - visibleMedals.length
  const labels = [
    ...visibleBadges.map(badge => badge.name),
    ...visibleMedals.map(medal => `${medalNames[medal.rank]} medal`),
  ]
  if (overflow > 0) labels.push(`${overflow} more`)
  const names = labels.join(', ')
  return (
    <a href="#achievements" aria-label={`Earned achievements: ${names}`} title={names}
      className="mr-auto flex shrink-0 items-center gap-1 rounded-sm">
      {visibleBadges.map(badge => <BadgeArt key={badge.id} id={badge.id} className="size-5 shrink-0" />)}
      {visibleMedals.map(medal => <MedalArt key={medal.mode + medal.periodStart} rank={medal.rank} className="size-5 shrink-0" />)}
      {overflow > 0 && <span className="text-xs" aria-hidden="true">+{overflow}</span>}
    </a>
  )
}
