import { postPrivateAccountData } from '@/app/request'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { useDispatch } from 'react-redux'
import type { AppDispatch } from '../../../app/store'
import { sessionApi } from '../session/sessionApi'
import { signInDestination } from '../session/returnTo'

export function PasswordRecovery({ resetting, search }: { resetting: boolean; search: string }) {
  const dispatch = useDispatch<AppDispatch>()
  const [state, setState] = useState<'ready' | 'pending' | 'done'>('ready')
  const [error, setError] = useState('')
  const pending = useRef(false)
  const params = new URLSearchParams(search)
  const user = params.get('user')
  const token = params.get('token')
  const invalidLink = resetting && (!user || !token)

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (pending.current || invalidLink) return
    const form = event.currentTarget
    const values = new FormData(form)
    const newPassword = String(values.get('newPassword') ?? '')
    if (resetting && newPassword !== values.get('confirmPassword')) {
      setError('The new passwords do not match.')
      return
    }

    pending.current = true
    setState('pending')
    setError('')
    try {
      const response = await postPrivateAccountData(resetting ? 'password-recovery/reset' : 'password-recovery/request',
        resetting ? { user, token, newPassword } : { username: String(values.get('username')).trim() })
      if (response.ok) {
        form.reset()
        if (resetting)
          await dispatch(sessionApi.util.upsertQueryData('getSession', undefined, null))
        setState('done')
        return
      }
      setError(response.status === 404 ? 'Password recovery is currently unavailable.'
        : response.status === 429 ? 'Too many attempts. Wait a moment and try again.'
        : response.status === 400 && resetting ? 'This link is invalid or expired. Request a new link.'
        : 'Could not complete password recovery. Try again.')
    } catch {
      setError('Could not complete password recovery. Try again.')
    } finally {
      pending.current = false
      setState(previous => previous === 'done' ? previous : 'ready')
    }
  }

  return (
    <main className="page-shell">
      <section className="sign-in-panel account-entry-panel">
        <h1>{resetting ? 'Reset password' : 'Forgot password'}</h1>
        {invalidLink ? <p role="alert">This link is invalid or expired. Request a new link.</p>
          : state === 'done' ? <p role="status">{resetting
            ? 'Password reset. Sign in with your new password.'
            : 'If your account has a confirmed email and a password, a reset link will be sent. Check your inbox.'}</p>
          : <form className="account-form" onSubmit={event => void submit(event)}>
            {resetting ? <>
              <label>New password<Input name="newPassword" type="password" autoComplete="new-password" minLength={12} maxLength={128} required /></label>
              <label>Confirm new password<Input name="confirmPassword" type="password" autoComplete="new-password" minLength={12} maxLength={128} required /></label>
              <p>Use 12 or more characters.</p>
            </> : <>
              <p>Enter your Joelitaire username to request a reset link for your confirmed email.</p>
              <label>Username<Input name="username" autoComplete="username" minLength={3} maxLength={64} required /></label>
            </>}
            <Button variant="primary" type="submit" disabled={state === 'pending'}>
              {state === 'pending' ? 'Please wait…' : resetting ? 'Reset password' : 'Send reset link'}
            </Button>
          </form>}
        {error && <p role="alert">{error}</p>}
        {resetting && state !== 'done' && <Button asChild><a href="#forgot-password">Request a new link</a></Button>}
        <Button asChild><a href={`#${signInDestination()}`}>Back to sign in</a></Button>
      </section>
    </main>
  )
}
