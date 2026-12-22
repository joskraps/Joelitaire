import { postPrivateAccountData } from '@/app/request'
import { api } from '@/app/api'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { useDispatch } from 'react-redux'
import { useNavigate } from 'react-router'
import type { AppDispatch } from '../../../app/store'
import { clearSavedDeal } from '../../solo/savedDeal'
import { sessionApi } from '../session/sessionApi'
import type { Account } from '../session/sessionApi'

export function DeleteAccount({ account }: { account: Account }) {
  const dispatch = useDispatch<AppDispatch>()
  const navigate = useNavigate()
  const [confirming, setConfirming] = useState(false)
  const [pending, setPending] = useState(false)
  const [confirmation, setConfirmation] = useState('')
  const [error, setError] = useState('')
  const locked = useRef(false)

  async function remove(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (locked.current || confirmation !== 'DELETE') return
    const form = new FormData(event.currentTarget)
    const password = account.hasPassword === false ? undefined : String(form.get('deletePassword'))
    locked.current = true
    setPending(true)
    setError('')
    try {
      const response = await postPrivateAccountData('delete', { confirmation, password })
      if (response.status === 204) {
        clearSavedDeal(account.id)
        dispatch(api.util.resetApiState())
        await dispatch(sessionApi.util.upsertQueryData('getSession', undefined, null))
        void navigate('/', { replace: true })
      } else {
        if (response.status === 401) dispatch(sessionApi.util.invalidateTags(['Session']))
        setError(response.status === 400 ? 'Check your current password and confirmation.'
          : response.status === 409 && account.hasPassword === false ? 'Sign out and sign back in before deleting your account.'
          : response.status === 429 ? 'Too many attempts. Wait a moment and try again.'
          : 'Could not delete the account. Try again.')
      }
    } catch {
      setError('Could not delete the account. Try again.')
    } finally {
      locked.current = false
      setPending(false)
    }
  }

  return (
    <>
      <p className="account-card-copy">Permanently remove your account, saved games, personal results and friendships. Shared results remain anonymous for other players.</p>
      {!confirming ? <Button onClick={() => setConfirming(true)}>Delete account</Button> : (
        <form className="account-form" onSubmit={event => void remove(event)}>
          <p className="text-destructive font-medium">This cannot be undone.</p>
          {account.appleLinked && <p>If Apple authorization cannot be revoked automatically, remove Joelitaire from your Apple Account settings after deletion.</p>}
          {account.hasPassword !== false &&
            <label>Password to delete account<Input name="deletePassword" type="password" autoComplete="current-password" maxLength={128} disabled={pending} required /></label>}
          {account.hasPassword === false && <p>Sign in with your linked provider again if your session is more than ten minutes old.</p>}
          <label>Type DELETE to confirm<Input name="confirmation" value={confirmation} onChange={event => setConfirmation(event.target.value)} autoComplete="off" disabled={pending} required /></label>
          <div className="actions">
            <Button type="submit" disabled={pending || confirmation !== 'DELETE'} variant="destructive">{pending ? 'Deleting…' : 'Permanently delete account'}</Button>
            <Button type="button" disabled={pending} onClick={() => {
              setConfirming(false)
              setConfirmation('')
              setError('')
            }}>Cancel</Button>
          </div>
          {error && <p role="alert">{error}</p>}
        </form>
      )}
    </>
  )
}
