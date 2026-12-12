import { Button } from '@/components/ui/button'
import { useState } from 'react'
import { useDispatch } from 'react-redux'
import type { AppDispatch } from '../../../app/store'
import { sessionApi } from '../session/sessionApi'

export function ConfirmEmail({ route }: { route: string }) {
  const dispatch = useDispatch<AppDispatch>()
  const [state, setState] = useState<'ready' | 'pending' | 'confirmed' | 'error'>('ready')
  const params = new URLSearchParams(route.slice('#confirm-email'.length))
  const user = params.get('user')
  const token = params.get('token')

  async function confirm() {
    if (state !== 'ready' || !user || !token) return
    setState('pending')
    try {
      const response = await fetch(new URL('/api/account/email/confirm', window.location.origin), {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-Joelitaire-Request': '1' },
        body: JSON.stringify({ user, token }),
        signal: AbortSignal.timeout(10_000),
      })
      if (!response.ok) {
        setState('error')
        return
      }
      await dispatch(sessionApi.endpoints.getSession.initiate(undefined, { forceRefetch: true, subscribe: false }))
      setState('confirmed')
    } catch {
      setState('error')
    }
  }

  return (
    <main className="page-shell">
      <div className="table-header"><h1>Confirm email</h1></div>
      <section className="welcome">
        {!user || !token || state === 'error' ? <p role="alert">This link could not be confirmed. Request a new link in Profile.</p>
          : state === 'confirmed' ? <p role="status">Email confirmed.</p>
          : <Button variant="primary" disabled={state === 'pending'} onClick={() => void confirm()}>
            {state === 'pending' ? 'Confirming…' : 'Confirm email address'}
          </Button>}
        <Button asChild><a href="#profile">Continue to Joelitaire</a></Button>
      </section>
    </main>
  )
}
