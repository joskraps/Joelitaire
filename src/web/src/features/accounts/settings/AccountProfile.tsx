import { PageHeading } from '@/components/ui/page-heading'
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
      <p>Sign-in username: {account.username}</p>
      <label>Display name<Input name="displayName" defaultValue={account.displayName ?? ''} maxLength={64}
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
      <label>Current password<Input name="currentPassword" type="password" autoComplete="current-password" maxLength={128} required /></label>
      <label>New password<Input name="newPassword" type="password" autoComplete="new-password" minLength={12} maxLength={128}
        aria-describedby="new-password-help" required /></label>
      <label>Confirm new password<Input name="confirmPassword" type="password" autoComplete="new-password" minLength={12} maxLength={128} required /></label>
      <p id="new-password-help" className="text-muted-foreground">Use 12 or more characters.</p>
      <Button variant="primary" type="submit" disabled={pending}>{pending ? 'Changing password…' : 'Change password'}</Button>
      {feedback && <p role={feedback.error ? 'alert' : 'status'}>{feedback.text}</p>}
    </form>
  )
}

function LinkedProviders({ account, restricted }: { account: Account; restricted: boolean }) {
  const { data } = useGetLoginProvidersQuery()
  const hasLinkedProvider = account.googleLinked || account.amazonLinked || account.appleLinked
  const canLinkProvider = !restricted && (data?.google || data?.amazon || data?.apple)
  if (!hasLinkedProvider && !canLinkProvider) return null

  return <Card asChild>
    <section aria-labelledby="sign-in-providers-heading">
      <h2 id="sign-in-providers-heading">Sign-in providers</h2>
      {account.googleLinked ? <p role="status">Google account linked.</p> : !restricted && <ExternalSignInButton provider="google" link />}
      {account.amazonLinked ? <p role="status">Amazon account linked.</p> : !restricted && <ExternalSignInButton provider="amazon" link />}
      {account.appleLinked ? <p role="status">Apple account linked.</p> : !restricted && <ExternalSignInButton provider="apple" link />}
    </section>
  </Card>
}
export function AccountProfile({ account, restricted = false }: { account: Account; restricted?: boolean }) {
  return (
    <main className="page-shell">
      <PageHeading title="Profile" back={!restricted} />
      {restricted && <p className="mt-4" role="status">Confirm your email before playing or linking a sign-in provider.</p>}
      <div className="mt-6 grid grid-cols-1 items-start gap-4 md:grid-cols-2">
        <Card asChild>
          <section aria-labelledby="account-email-heading">
            <h2 id="account-email-heading">Email</h2>
            <AccountEmailForm account={account} />
          </section>
        </Card>
        <Card asChild>
          <section aria-labelledby="display-name-heading">
            <h2 id="display-name-heading">Display name</h2>
            <DisplayNameForm account={account} />
          </section>
        </Card>
        <Card asChild>
          <section aria-labelledby="password-heading">
            <h2 id="password-heading">Password</h2>
            {account.hasPassword === false ? <p>You sign in with {[account.googleLinked && 'Google', account.amazonLinked && 'Amazon', account.appleLinked && 'Apple'].filter(Boolean).join(' or ') || 'your linked provider'}.</p> : <PasswordForm />}
          </section>
        </Card>
        <LinkedProviders account={account} restricted={restricted} />
        <Card asChild>
          <section aria-labelledby="delete-account-heading">
            <h2 id="delete-account-heading">Delete account</h2>
            <DeleteAccount account={account} />
          </section>
        </Card>
      </div>
    </main>
  )
}
