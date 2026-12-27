import { Button } from '@/components/ui/button'
import type { ReactNode } from 'react'
import { useGetSessionQuery } from './session/sessionApi'
import type { Account } from './session/sessionApi'
import { ApplicationLayout } from '../../app/ApplicationLayout'
import { useLocation } from 'react-router'
import { AccountProfile } from './settings/AccountProfile'
import { ConfirmEmail } from './settings/ConfirmEmail'
import { ExternalSignInResult } from './external/ExternalSignIn'
import { SignIn } from './sign-in/SignIn'
import { PasswordRecovery } from './password-recovery/PasswordRecovery'

import { AccountInformation } from './support/AccountInformation'
import { SupporterPackAccess } from '../gameplay/deck-themes/useDeckTheme'

export function AccountGate({ children }: { children: (accountId: string, account: Account) => ReactNode }) {
  const { pathname, search } = useLocation()
  const route = '#' + pathname.slice(1) + search
  const { data: account, isFetching, isError, refetch } = useGetSessionQuery()
  function renderScreen() {
    if (pathname === '/support' || pathname === '/privacy') return <AccountInformation privacy={pathname === '/privacy'} />
    if (pathname.startsWith('/google/')) return <ExternalSignInResult key={route} route={route} provider='google' />
    if (pathname.startsWith('/amazon/')) return <ExternalSignInResult key={route} route={route} provider='amazon' />
    if (pathname.startsWith('/apple/')) return <ExternalSignInResult key={route} route={route} provider='apple' />
    if (pathname === '/forgot-password' || pathname === '/reset-password')
      return <PasswordRecovery key={route} resetting={pathname === '/reset-password'} search={search} />
    if (pathname === '/confirm-email') return <ConfirmEmail key={route} route={route} />
    if (account?.confirmationRequired && !account.emailConfirmed)
      return <AccountProfile account={account} restricted />
    if (account) return children(account.id, account)

    return (
      <main className="page-shell">
        {isFetching && account === undefined ? <p role="status">Checking your session…</p> : isError ? (
          <section className="welcome">
            <p role="alert">Could not check your session.</p>
            <div className="actions"><Button onClick={() => void refetch()}>Retry session</Button></div>
          </section>
        ) : (
          <SignIn />
        )}
      </main>
    )
  }

  return <ApplicationLayout account={account}>
    <SupporterPackAccess value={account?.supporterPack === true}>{renderScreen()}</SupporterPackAccess>
  </ApplicationLayout>
}
