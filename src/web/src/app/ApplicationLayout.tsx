import { useLocation } from 'react-router'
import type { ReactNode } from 'react'
import { lazy, Suspense } from 'react'
import { AccountMenu } from '../features/accounts/session/AccountMenu'
import type { Account } from '../features/accounts/session/sessionApi'
import { EarnedAchievements } from '../features/profile/achievements/EarnedAchievements'
import { ServerLatency } from '../features/server-status/ServerLatency'
import { ColorSchemeToggle } from '../features/appearance/ColorSchemeToggle'
const SocialNotifications = lazy(() => import('../features/social/SocialNotifications')
  .then(module => ({ default: module.SocialNotifications })))

export function ApplicationLayout({ account, children }: { account?: Account | null; children: ReactNode }) {
  const { pathname } = useLocation()
  const isHome = pathname === '/' || pathname === '/home'
  return (
    <div className="app-layout">
      <header className="app-header">
        <a className="app-wordmark" href="#home" aria-label="Joelitaire home" aria-current={isHome ? 'page' : undefined}>Joelitaire</a>
        <div className="flex items-center gap-2">
          <ColorSchemeToggle />
          {account ? <>
            {(!account.confirmationRequired || account.emailConfirmed) && <Suspense fallback={null}>
              <SocialNotifications key={account.id} accountId={account.id} />
            </Suspense>}
            <AccountMenu account={account} />
          </> : <nav aria-label="Account help" className="flex gap-3 text-sm"><a className="underline" href="#support">Support</a><a className="underline" href="#privacy">Privacy</a></nav>}
        </div>
      </header>
      <div className="app-content">{children}</div>
      <footer className="flex items-center justify-end border-t border-border bg-card px-[clamp(1rem,3vw,2.5rem)] py-1.5 text-xs text-muted-foreground">
        {account && <EarnedAchievements accountId={account.id} />}
        <ServerLatency />
      </footer>
    </div>
  )
}
