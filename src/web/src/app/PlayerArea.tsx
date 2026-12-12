import { useHashRoute } from './useHashRoute'
import { AccountProfile } from '../features/accounts/settings/AccountProfile'
import type { Account } from '../features/accounts/session/sessionApi'
import { PlayerHome } from '../features/home/PlayerHome'
import { useGetModesQuery } from '../features/home/modesApi'
import { GameHistory } from '../features/profile/history/GameHistory'
import { RankedRace } from '../features/race/ranked/RankedRace'
import { RaceRoute } from '../features/race/RaceRoute'
import { WeeklySolo } from '../features/solo/weekly/WeeklySolo'
import { SoloRoute } from '../features/solo/SoloRoute'

export function PlayerArea({ accountId, account }: { accountId: string; account?: Account }) {
  const route = useHashRoute()
  const profileRoute = route === '#profile' || route === '#account/name' || route === '#account/password'
  const { data: modes, isError, refetch } = useGetModesQuery(accountId, {
    skip: route === '#history' || profileRoute,
    refetchOnMountOrArgChange: true,
    pollingInterval: 30_000,
  })
  if (account && profileRoute) return <AccountProfile key={account.id} account={account} />
  if (route === '#history') return <GameHistory key={accountId} accountId={accountId} />
  if (route === '#ranked' || route.startsWith('#ranked/')) return <RankedRace accountId={accountId} route={route} mode={isError ? undefined : modes?.rankedRace} />
  if (route === '#race' || route.startsWith('#race/')) {
    return <RaceRoute accountId={accountId} route={route} mode={modes?.sameDealRace} isError={isError} />
  }
  if (route === '#daily' || route.startsWith('#daily/')) return <WeeklySolo daily accountId={accountId} route={route} mode={isError ? undefined : modes?.dailySolo} />
  if (route === '#weekly' || route.startsWith('#weekly/')) return <WeeklySolo accountId={accountId} route={route} mode={isError ? undefined : modes?.weeklySolo} />
  if (route === '#solo' || route === '#solo/new') {
    return <SoloRoute accountId={accountId} route={route} mode={modes?.solo} isError={isError} retryModes={refetch} />
  }
  return <PlayerHome accountId={accountId} modes={isError ? undefined : modes} retryModes={isError ? refetch : undefined} />
}
