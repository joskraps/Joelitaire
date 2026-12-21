import { hasHttpStatus, postPrivateAccountData } from '@/app/request'
import { useNavigate } from 'react-router'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { useCallback, useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { useDispatch } from 'react-redux'
import type { AppDispatch } from '../../../app/store'
import { sessionApi } from '../session/sessionApi'
import { useCompleteGoogleLoginMutation, useGetLoginProvidersQuery } from './googleApi'

export function GoogleSignInButton({ link = false }: { link?: boolean }) {
  const { data } = useGetLoginProvidersQuery()
  if (!data) return null
  const href = data.google ? (link ? '/api/account/google/start?link=true' : '/api/account/google/start')
    : link ? undefined : data.googleSignInUrl
  if (!href) return null
  return (
    <Button asChild>
      <a href={href}>
        {link ? 'Link Google account' : 'Continue with Google'}
      </a>
    </Button>
  )
}

export function GoogleSignInResult({ route }: { route: string }) {
  const navigate = useNavigate()
  const dispatch = useDispatch<AppDispatch>()
  const [complete, { isLoading }] = useCompleteGoogleLoginMutation()
  const started = useRef(false)
  const [step, setStep] = useState<'chooseUsername' | 'linkExisting'>()
  const [linking, setLinking] = useState(false)
  const busy = isLoading || linking
  const [error, setError] = useState(route === '#google/error'
    ? 'Google sign-in was canceled or could not be completed.'
    : route === '#google/reauth' ? 'Sign out and sign back in before linking Google.' : '')

  const openAccount = useCallback(async (destination: '#home' | '#profile') => {
    await dispatch(sessionApi.endpoints.getSession.initiate(undefined, { forceRefetch: true, subscribe: false }))
    void navigate('/' + destination.slice(1), { replace: true })
  }, [dispatch, navigate])

  useEffect(() => {
    if (route !== '#google/complete' || started.current) return
    started.current = true
    void complete(undefined).unwrap().then(async ({ status }) => {
      if (status === 'chooseUsername' || status === 'linkExisting') {
        setStep(status)
        return
      }
      await openAccount(status === 'linked' ? '#profile' : '#home')
    }, (failure: unknown) => setError(errorText(failure)))
  }, [route, complete, openAccount])

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    setError('')
    const fields = new FormData(event.currentTarget)
    const username = String(fields.get('username')).trim()
    setLinking(step === 'linkExisting')
    try {
      if (step === 'linkExisting') {
        await linkExisting(username, String(fields.get('password')))
      } else {
        await complete(username).unwrap()
      }
      await openAccount('#home')
    } catch (failure) {
      setError(errorText(failure))
    } finally {
      setLinking(false)
    }
  }

  return (
    <main className="page-shell">
      <div className="table-header"><h1>Google sign-in</h1></div>
      <section className="welcome">
        {step && (
          <form className="account-form" onSubmit={(event) => void submit(event)}>
            {step === 'linkExisting' && (
              <p>We found a Joelitaire account with the same confirmed email. Sign in to that account to link Google and keep your game history.</p>
            )}
            <label>{step === 'linkExisting' ? 'Joelitaire username' : 'Choose a Joelitaire username'}
              <Input name="username" autoComplete="username" minLength={3} maxLength={64} required />
            </label>
            {step === 'linkExisting' && (
              <label>Joelitaire password<Input name="password" type="password" autoComplete="current-password"
                minLength={12} maxLength={128} required /></label>
            )}
            <Button variant="primary" type="submit" disabled={busy}>
              {step === 'linkExisting' ? (busy ? 'Linking…' : 'Link existing account') : (busy ? 'Creating account…' : 'Create account')}
            </Button>
          </form>
        )}
        {error ? <p role="alert">{error}</p> : !step && <p role="status">Finishing Google sign-in…</p>}
        <Button asChild><a href="#home">{step ? 'Cancel' : 'Return to Joelitaire'}</a></Button>
      </section>
    </main>
  )
}

function errorText(error: unknown) {
  if (hasHttpStatus(error, 429)) return 'Too many account attempts. Wait a moment and try again.'
  if (typeof error === 'object' && error && 'data' in error && typeof error.data === 'string') return error.data
  return 'Could not complete Google sign-in. Try again.'
}


async function linkExisting(username: string, password: string) {
  // Keep the existing account password out of the Redux store.
  const response = await postPrivateAccountData('google/link-existing', { username, password })
  if (!response.ok) {
    const data: unknown = await response.json().catch(() => undefined)
    throw { data, status: response.status }
  }
}