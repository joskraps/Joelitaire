import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { StatusLabel } from '@/components/ui/status-label'
import { useState } from 'react'
import type { FormEvent } from 'react'
import { useDispatch } from 'react-redux'
import type { AppDispatch } from '../../../app/store'
import { sessionApi } from '../session/sessionApi'
import { useResendEmailConfirmationMutation, useUpdateEmailMutation } from './settingsApi'
import type { Account } from '../session/sessionApi'

export function AccountEmailForm({ account }: { account: Account }) {
  const dispatch = useDispatch<AppDispatch>()
  const [save, { isLoading: saving }] = useUpdateEmailMutation()
  const [resend, { isLoading: sending }] = useResendEmailConfirmationMutation()
  const [feedback, setFeedback] = useState<{ text: string; error: boolean }>()

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (account.email || saving || sending) return
    const address = String(new FormData(event.currentTarget).get('email')).trim()
    setFeedback(undefined)
    try {
      const result = await save(address).unwrap()
      await dispatch(sessionApi.util.upsertQueryData('getSession', undefined, result.account))
      const awaitingConfirmation = result.account.confirmationRequired && !result.account.emailConfirmed
      setFeedback({
        text: result.sent ? 'Email saved. Check your inbox for a confirmation link.'
          : awaitingConfirmation ? 'Email saved. Use Resend confirmation if you need a new link.' : 'Email saved.',
        error: false,
      })
    } catch {
      setFeedback({ text: 'Could not save your email. Check the address and try again.', error: true })
    }
  }

  async function sendAgain() {
    setFeedback(undefined)
    try {
      await resend().unwrap()
      setFeedback({ text: 'Confirmation email sent.', error: false })
    } catch {
      setFeedback({ text: 'Could not send the confirmation email. Wait a moment and try again.', error: true })
    }
  }

  return (
    <form className="account-form" onSubmit={(event) => void submit(event)}>
      <label>Email address<Input key={account.email} name="email" type="email" autoComplete="email"
        defaultValue={account.email ?? ''} maxLength={256} readOnly={Boolean(account.email)} disabled={saving || sending} aria-describedby="email-permanence" required /></label>
      <p id="email-permanence" className="text-muted-foreground">Your Joelitaire email address cannot be changed once saved.</p>
      {account.email && <StatusLabel tone={account.emailConfirmed ? 'positive' : 'warning'}>{account.emailConfirmed ? 'Email confirmed' : 'Email unconfirmed'}</StatusLabel>}
      <div className="actions">
        {!account.email && <Button variant="primary" type="submit" disabled={saving || sending}>{saving ? 'Saving…' : 'Save email'}</Button>}
        {account.confirmationRequired && account.email && !account.emailConfirmed && (
          <Button type="button" disabled={saving || sending} onClick={() => void sendAgain()}>
            {sending ? 'Sending…' : 'Resend confirmation'}
          </Button>
        )}
      </div>
      {feedback && <p role={feedback.error ? 'alert' : 'status'}>{feedback.text}</p>}
    </form>
  )
}
