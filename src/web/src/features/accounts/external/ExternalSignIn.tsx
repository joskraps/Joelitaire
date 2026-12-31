import { hasHttpStatus, postPrivateAccountData } from '@/app/request'
import { useLocation, useNavigate } from 'react-router'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { useCallback, useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { useDispatch } from 'react-redux'
import type { AppDispatch } from '../../../app/store'
import { sessionApi } from '../session/sessionApi'
import { useCompleteExternalLoginMutation, useGetLoginProvidersQuery } from './externalApi'
import type { LoginProvider } from './externalApi'
import { clearSignInDestination, rememberSignInDestination, signInDestination } from '../session/returnTo'

const providerNames = { google: 'Google', amazon: 'Amazon', apple: 'Apple' }

export function ExternalSignInButton({ provider, link = false }: { provider: LoginProvider; link?: boolean }) {
  const { pathname, search } = useLocation()
  const { data } = useGetLoginProvidersQuery()
  if (!data) return null
  const name = providerNames[provider]
  const startPath = link && provider !== 'google' ? 'link/start' : link ? 'start?link=true' : 'start'
  const href = data[provider] ? `/api/account/${provider}/${startPath}`
    : link ? undefined : data[`${provider}SignInUrl`]
  if (!href) return null
  return (
    <Button asChild>
      <a href={href} onClick={() => { if (!link) rememberSignInDestination(pathname + search) }}>
        {link ? `Link ${name} account` : `Continue with ${name}`}
      </a>
    </Button>
  )
}

export function ExternalSignInResult({ route, provider }: { route: string; provider: LoginProvider }) {
  const name = providerNames[provider]
  const navigate = useNavigate()
  const dispatch = useDispatch<AppDispatch>()
  const [complete, { isLoading }] = useCompleteExternalLoginMutation()
  const started = useRef(false)
  const [step, setStep] = useState<'chooseUsername' | 'linkExisting'>()
  const [linking, setLinking] = useState(false)
  const busy = isLoading || linking
  const [error, setError] = useState(route === `#${provider}/error`
    ? `${name} sign-in was canceled or could not be completed.`
    : route === `#${provider}/reauth` ? `Sign out and sign back in before linking ${name}.` : '')

  const openAccount = useCallback(async (destination: '#home' | '#profile') => {
    await dispatch(sessionApi.endpoints.getSession.initiate(undefined, { forceRefetch: true, subscribe: false }))
    const next = destination === '#profile' ? '/profile' : signInDestination()
    clearSignInDestination()
    void navigate(next, { replace: true })
  }, [dispatch, navigate])

  useEffect(() => {
    if (route !== `#${provider}/complete` || started.current) return
    started.current = true
    void complete({ provider }).unwrap().then(async ({ status }) => {
      if (status === 'chooseUsername' || status === 'linkExisting') {
        setStep(status)
        return
      }
      await openAccount(status === 'linked' ? '#profile' : '#home')
    }, (failure: unknown) => setError(errorText(failure, name)))
  }, [route, provider, name, complete, openAccount])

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
        await complete({ provider, username }).unwrap()
      }
      await openAccount('#home')
    } catch (failure) {
      setError(errorText(failure, name))
    } finally {
      setLinking(false)
    }
  }

  return (
    <main className="page-shell">
      <section className="sign-in-panel account-entry-panel">
        <h1>{name} sign-in</h1>
        {step && (
          <form className="account-form" onSubmit={(event) => void submit(event)}>
            {provider !== 'google' && step === 'chooseUsername' && <p>Already have an account? <a className="underline" href="#home">Sign in to link {name}</a> from Profile.</p>}
            {provider === 'google' && step === 'chooseUsername' && <p>If Google supplies a verified email, it becomes your Joelitaire email and cannot be changed once assigned.</p>}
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
        {error ? <p role="alert">{error}</p> : !step && <p role="status">Finishing {name} sign-in…</p>}
        <Button asChild><a href={`#${signInDestination()}`}>{step ? 'Cancel' : 'Return to Joelitaire'}</a></Button>
      </section>
    </main>
  )
}

function errorText(error: unknown, name: string) {
  if (hasHttpStatus(error, 429)) return 'Too many account attempts. Wait a moment and try again.'
  if (typeof error === 'object' && error && 'data' in error && typeof error.data === 'string') return error.data
  return `Could not complete ${name} sign-in. Try again.`
}


async function linkExisting(username: string, password: string) {
  // Keep the existing account password out of the Redux store.
  const response = await postPrivateAccountData('google/link-existing', { username, password })
  if (!response.ok) {
    const data: unknown = await response.json().catch(() => undefined)
    throw { data, status: response.status }
  }
}
