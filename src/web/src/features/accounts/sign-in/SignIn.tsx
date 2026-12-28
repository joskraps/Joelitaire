import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { useState } from 'react'
import type { FormEvent } from 'react'
import { useDispatch } from 'react-redux'
import type { AppDispatch } from '../../../app/store'
import { ExternalSignInButton } from '../external/ExternalSignIn'
import { sessionApi } from '../session/sessionApi'
import { useAuthenticateMutation } from './signInApi'
import { useLocation } from 'react-router'
import { clearSignInDestination, rememberSignInDestination } from '../session/returnTo'

export function SignIn() {
  const dispatch = useDispatch<AppDispatch>()
  const { pathname, search } = useLocation()
  const [authenticate, { isLoading: signingIn }] = useAuthenticateMutation()
  const [mode, setMode] = useState<'login' | 'register'>('login')
  const [message, setMessage] = useState('')

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (signingIn) return
    const form = new FormData(event.currentTarget)
    const email = String(form.get('email') ?? '').trim()
    const credentials = { username: String(form.get('username')), password: String(form.get('password')), ...email && { email } }
    setMessage('')
    try {
      const session = await authenticate({ mode, credentials }).unwrap()
      clearSignInDestination()
      setMode('login')
      await dispatch(sessionApi.util.upsertQueryData('getSession', undefined, session))
    } catch (error) {
      const status = typeof error === 'object' && error !== null && 'status' in error ? error.status : undefined
      setMessage(status === 401 ? 'Username or password is incorrect, or the account is temporarily locked.'
        : status === 429 ? 'Too many account attempts. Wait a moment and try again.'
        : status === 400 ? 'Choose an available username and a password of at least 12 characters.'
        : 'Could not reach the accounts service. Try again.')
    }
  }

  const registering = mode === 'register'
  return (
    <Card asChild className="sign-in-panel">
      <section aria-labelledby="sign-in-heading">
        <h1 id="sign-in-heading">{registering ? 'Create an account' : 'Sign in'}</h1>
        <form className="account-form sign-in-form" onSubmit={(event) => void submit(event)}>
          <label>Username<Input name="username" autoComplete="username" minLength={3} maxLength={64} required /></label>
          <div className="sign-in-field">
            <div className="sign-in-password-heading">
              <label htmlFor="sign-in-password">Password</label>
              {!registering && <a href="#forgot-password" onClick={() => rememberSignInDestination(pathname + search)}>Forgot password?</a>}
            </div>
            <Input id="sign-in-password" key={mode} name="password" type="password" minLength={12} maxLength={128}
              autoComplete={registering ? 'new-password' : 'current-password'}
              aria-describedby={registering ? 'sign-in-password-help' : undefined} required />
            {registering && <p id="sign-in-password-help" className="sign-in-help">Use 12 or more characters.</p>}
          </div>
          {registering && <label>Email address<Input name="email" type="email" autoComplete="email" maxLength={256} /></label>}
          {registering && <p className="sign-in-help">Your Joelitaire email cannot be changed once saved.</p>}
          {message && <p role="alert">{message}</p>}
          <Button variant="primary" className="w-full" disabled={signingIn} type="submit">
            {signingIn ? (registering ? 'Creating account…' : 'Signing in…') : registering ? 'Register' : 'Sign in'}
          </Button>
        </form>
        <div className="sign-in-providers" role="group" aria-label="Other sign-in options">
          <ExternalSignInButton provider="google" />
          <ExternalSignInButton provider="amazon" />
          <ExternalSignInButton provider="apple" />
        </div>
        <Button variant="ghost" className="w-full" disabled={signingIn} type="button" onClick={() => {
          setMessage('')
          setMode(registering ? 'login' : 'register')
        }}>{registering ? 'Back to sign in' : 'Create account'}</Button>
      </section>
    </Card>
  )
}
