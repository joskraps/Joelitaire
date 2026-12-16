import { RouteErrorBoundary } from './RouteErrorBoundary'
import { lazy, Suspense } from 'react'
import { Route, Routes, useLocation } from 'react-router'
import { AccountProfile } from '../features/accounts/settings/AccountProfile'
import type { Account } from '../features/accounts/session/sessionApi'
import { PlayerHome } from '../features/home/PlayerHome'
import { useGetModesQuery } from '../features/home/modesApi'
const PlayerStats = lazy(() => import('../features/profile/stats/PlayerStats').then(module => ({ default: module.PlayerStats })))
const GameHistory = lazy(() => import('../features/profile/history/GameHistory').then(module => ({ default: module.GameHistory })))
const RankedRace = lazy(() => import('../features/race/ranked/RankedRace').then(module => ({ default: module.RankedRace })))
const RaceRoute = lazy(() => import('../features/race/RaceRoute').then(module => ({ default: module.RaceRoute })))
const WeeklySolo = lazy(() => import('../features/solo/weekly/WeeklySolo').then(module => ({ default: module.WeeklySolo })))
const SoloRoute = lazy(() => import('../features/solo/SoloRoute').then(module => ({ default: module.SoloRoute })))

export function PlayerArea({ accountId, account }: { accountId: string; account?: Account }) {
  const { pathname } = useLocation()
  const route = '#' + pathname.slice(1)
  const skip = ['/history', '/stats', '/profile', '/account/name', '/account/password'].includes(pathname.toLowerCase())
  const { data: modes, isError, refetch } = useGetModesQuery(accountId, {
    skip,
    refetchOnMountOrArgChange: true,
    pollingInterval: 30_000,
  })
  const available = isError ? undefined : modes
  const home = <PlayerHome accountId={accountId} modes={available} retryModes={isError ? refetch : undefined} />
  const profile = account ? <AccountProfile key={account.id} account={account} /> : home
  const solo = <SoloRoute accountId={accountId} route={route} mode={modes?.solo} isError={isError} retryModes={refetch} />

  return (
    <RouteErrorBoundary route={pathname}>
      <Suspense fallback={<main className="page-shell"><p role="status">Loading page…</p></main>}>
        <Routes>
          <Route path="/profile" caseSensitive element={profile} />
          <Route path="/account/name" caseSensitive element={profile} />
          <Route path="/account/password" caseSensitive element={profile} />
          <Route path="/stats" caseSensitive element={<PlayerStats key={accountId} accountId={accountId} />} />
          <Route path="/history" caseSensitive element={<GameHistory key={accountId} accountId={accountId} />} />
          <Route path="/ranked/*" caseSensitive element={<RankedRace accountId={accountId} route={route} mode={available?.rankedRace} />} />
          <Route path="/race/*" caseSensitive element={<RaceRoute accountId={accountId} route={route} mode={modes?.sameDealRace} isError={isError} />} />
          <Route path="/daily/*" caseSensitive element={<WeeklySolo daily accountId={accountId} route={route} mode={available?.dailySolo} />} />
          <Route path="/weekly/*" caseSensitive element={<WeeklySolo accountId={accountId} route={route} mode={available?.weeklySolo} />} />
          <Route path="/solo" caseSensitive element={solo} />
          <Route path="/solo/new" caseSensitive element={solo} />
          <Route path="*" element={home} />
        </Routes>
      </Suspense>
    </RouteErrorBoundary>
  )
}
