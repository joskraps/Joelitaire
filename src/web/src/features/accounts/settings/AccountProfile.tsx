import { AccountPage } from '@/app/AccountPage'
import { StatusLabel } from '@/components/ui/status-label'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { useDispatch } from 'react-redux'
import type { AppDispatch } from '../../../app/store'
import { sessionApi } from '../session/sessionApi'
import { useUpdateDisplayNameMutation } from './settingsApi'
import type { Account } from '../session/sessionApi'
import { AccountEmailForm } from './AccountEmailForm'

import { ExternalSignInButton } from '../external/ExternalSignIn'
import { useGetLoginProvidersQuery } from '../external/externalApi'
import { changePassword } from './changePassword'
import { DeckAppearance } from './DeckAppearance'
import { DeleteAccount } from '../delete-account/DeleteAccount'

function DisplayNameForm({ account }: { account: Account }) {
  const [save, { isLoading }] = useUpdateDisplayNameMutation()
  const dispatch = useDispatch<AppDispatch>()
  const [feedback, setFeedback] = useState<{ text: string; error: boolean }>()

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (isLoading) return
    const displayName = String(new FormData(event.currentTarget).get('displayName')).trim()
    setFeedback(undefined)
    try {
      const profile = await save(displayName).unwrap()
      await dispatch(sessionApi.util.upsertQueryData('getSession', undefined, profile))
      setFeedback({ text: 'Display name saved.', error: false })
    } catch (failure) {
      if (typeof failure === 'object' && failure && 'status' in failure && failure.status === 401)
        dispatch(sessionApi.util.invalidateTags(['Session']))
      setFeedback({ text: 'Could not save the display name. Check the name and try again.', error: true })
    }
  }

  return (
    <form className="account-form" onSubmit={(event) => void submit(event)}>
      <p className="account-card-copy">Sign-in username: {account.username}</p>
      <label>Display name<Input name="displayName" defaultValue={account.displayName ?? ''} maxLength={64} disabled={isLoading}
        aria-describedby="display-name-help" autoComplete="nickname" /></label>
      <p id="display-name-help" className="text-muted-foreground">Leave blank to use your sign-in username.</p>
      <Button variant="primary" type="submit" disabled={isLoading}>{isLoading ? 'Saving…' : 'Save display name'}</Button>
      {feedback && <p role={feedback.error ? 'alert' : 'status'}>{feedback.text}</p>}
    </form>
  )
}

function PasswordForm() {
  const dispatch = useDispatch<AppDispatch>()
  const [pending, setPending] = useState(false)
  const locked = useRef(false)
  const [feedback, setFeedback] = useState<{ text: string; error: boolean }>()

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (locked.current) return
    const form = event.currentTarget
    const data = new FormData(form)
    const next = String(data.get('newPassword'))
    if (next !== data.get('confirmPassword')) {
      setFeedback({ text: 'The new passwords do not match.', error: true })
      return
    }

    locked.current = true
    setPending(true)
    setFeedback(undefined)
    try {
      const status = await changePassword(String(data.get('currentPassword')), next)
      if (status === 204) {
        form.reset()
        setFeedback({ text: 'Password changed.', error: false })
      } else {
        if (status === 401) dispatch(sessionApi.util.invalidateTags(['Session']))
        const text = status === 400 ? 'Check your current password and try again.'
          : status === 429 ? 'Too many attempts. Wait a moment and try again.' : 'Could not change the password. Try again.'
        setFeedback({ text, error: true })
      }
    } catch {
      setFeedback({ text: 'Could not change the password. Try again.', error: true })
    } finally {
      locked.current = false
      setPending(false)
    }
  }

  return (
    <form className="account-form" onSubmit={(event) => void submit(event)}>
      <label>Current password<Input name="currentPassword" type="password" autoComplete="current-password" maxLength={128} disabled={pending} required /></label>
      <label>New password<Input name="newPassword" type="password" autoComplete="new-password" minLength={12} maxLength={128} disabled={pending}
        aria-describedby="new-password-help" required /></label>
      <label>Confirm new password<Input name="confirmPassword" type="password" autoComplete="new-password" minLength={12} maxLength={128} disabled={pending} required /></label>
      <p id="new-password-help" className="text-muted-foreground">Use 12 or more characters.</p>
      <Button variant="primary" type="submit" disabled={pending}>{pending ? 'Changing password…' : 'Change password'}</Button>
      {feedback && <p role={feedback.error ? 'alert' : 'status'}>{feedback.text}</p>}
    </form>
  )
}

function LinkedProviders({ account, restricted }: { account: Account; restricted: boolean }) {
  const { data } = useGetLoginProvidersQuery()
  const providers = [
    { id: 'google', name: 'Google', linked: account.googleLinked },
    { id: 'amazon', name: 'Amazon', linked: account.amazonLinked },
    { id: 'apple', name: 'Apple', linked: account.appleLinked },
  ] as const
  const visible = providers.filter(provider => provider.linked || (!restricted && data?.[provider.id]))
  if (!visible.length) return null

  return <Card asChild className="account-card">
    <section aria-labelledby="sign-in-providers-heading">
      <h3 id="sign-in-providers-heading">Sign-in providers</h3>
      <p className="account-card-copy">Link another sign-in provider to access the same account and game history.</p>
      {visible.map(provider => <div className="provider-row" key={provider.id}>
        {provider.linked ? <p role="status"><StatusLabel tone="positive">{provider.name} account linked.</StatusLabel></p>
          : <ExternalSignInButton provider={provider.id} link />}
      </div>)}
    </section>
  </Card>
}

export function AccountProfile({ account, restricted = false }: { account: Account; restricted?: boolean }) {
  return (
    <AccountPage title="Profile" description="Manage your account details and sign-in security." restricted={restricted}>
      {!restricted && <nav className="actions" aria-label="Profile sections">
        {[
          ['account-details-heading', 'Account details'],
          ['appearance-heading', 'Appearance'],
          ['account-security-heading', 'Sign-in and security'],
          ['delete-account-heading', 'Delete account'],
        ].map(([id, label]) => <Button key={id} variant="ghost" aria-label={`Go to ${label}`} onClick={() => {
          const heading = document.getElementById(id)
          heading?.focus({ preventScroll: true })
          heading?.scrollIntoView?.({ block: 'start' })
        }}>{label}</Button>)}
      </nav>}
      {restricted && <Card className="account-restriction" role="status">
        <strong>Email confirmation required</strong>
        <p className="account-card-copy">Confirm your email before playing or linking a sign-in provider.</p>
      </Card>}
      <section className="account-section" aria-labelledby="account-details-heading">
        <h2 id="account-details-heading" tabIndex={-1}>Account details</h2>
        <div className="account-two-columns">
          <Card asChild className="account-card">
            <section aria-labelledby="account-email-heading">
              <h3 id="account-email-heading">Email</h3>
              <AccountEmailForm account={account} />
            </section>
          </Card>
          <Card asChild className="account-card">
            <section aria-labelledby="display-name-heading">
              <h3 id="display-name-heading">Display name</h3>
              <DisplayNameForm account={account} />
            </section>
          </Card>
        </div>
      </section>
      {!restricted && <DeckAppearance />}
      <section className="account-section" aria-labelledby="account-security-heading">
        <h2 id="account-security-heading" tabIndex={-1}>Sign-in and security</h2>
        <div className="account-two-columns">
          <Card asChild className="account-card">
            <section aria-labelledby="password-heading">
              <h3 id="password-heading">Password</h3>
              {account.hasPassword === false ? <p className="account-card-copy">You sign in with {[account.googleLinked && 'Google', account.amazonLinked && 'Amazon', account.appleLinked && 'Apple'].filter(Boolean).join(' or ') || 'your linked provider'}.</p> : <PasswordForm />}
            </section>
          </Card>
          <LinkedProviders account={account} restricted={restricted} />
        </div>
      </section>
      <section className="account-section" aria-labelledby="delete-account-heading">
        <h2 id="delete-account-heading" tabIndex={-1}>Delete account</h2>
        <Card asChild className="account-card danger-panel">
          <div><DeleteAccount account={account} /></div>
        </Card>
      </section>
    </AccountPage>
  )
}
