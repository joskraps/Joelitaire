import { useGetAchievementsQuery } from './achievementsApi'

export function BadgeEarnedNotice({ accountId, gameId }: { accountId: string; gameId: string }) {
  const { currentData } = useGetAchievementsQuery(accountId, { refetchOnMountOrArgChange: true })
  const names = currentData?.filter(badge => badge.earnedGameId === gameId).map(badge => badge.name) ?? []
  if (!names.length) return null

  return (
    <p role="status" className="notice rounded-md border border-ring bg-card px-3 py-2 text-sm">
      <strong>{names.length === 1 ? 'Badge earned' : 'Badges earned'}</strong> · {names.join(', ')}
      {' · '}<a className="underline" href="#achievements">View achievements</a>
    </p>
  )
}
