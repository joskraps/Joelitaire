import { Button } from '@/components/ui/button'
import {
  DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { useState } from 'react'
import { useGetAdminAccessQuery } from '../../admin/users/adminUsersApi'
import { useLocation, useNavigate } from 'react-router'
import { useDispatch } from 'react-redux'
import type { AppDispatch } from '../../../app/store'
import { sessionApi, useSignOutMutation } from './sessionApi'
import type { Account } from './sessionApi'

export function AccountMenu({ account }: { account: Account }) {
  const navigate = useNavigate()
  const { pathname } = useLocation()
  const dispatch = useDispatch<AppDispatch>()
  const [signOut, { isLoading }] = useSignOutMutation()
  const [error, setError] = useState(false)
  const [open, setOpen] = useState(false)
  const access = useGetAdminAccessQuery(account.id, { skip: !open, refetchOnMountOrArgChange: true })
  const canReadUsers = !access.isFetching && !access.isError && access.currentData?.permissions.includes('admin.users.read')

  async function logout() {
    setError(false)
    try {
      await signOut().unwrap()
      void navigate('/', { replace: true })
      await dispatch(sessionApi.util.upsertQueryData('getSession', undefined, null))
    } catch {
      setError(true)
    }
  }

  return (
    <div className="grid justify-items-end gap-2">
      <DropdownMenu open={open} onOpenChange={setOpen}>
        <DropdownMenuTrigger asChild>
          <Button aria-label="Account menu" disabled={isLoading} className="size-11 rounded-full p-0">
            <svg aria-hidden="true" viewBox="0 0 24 24" className="size-5" fill="none" stroke="currentColor" strokeWidth="1.7">
              <circle cx="12" cy="8" r="3.2" />
              <path d="M5 20v-1a7 7 0 0 1 14 0v1" strokeLinecap="round" />
            </svg>
          </Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent>
          <DropdownMenuLabel>{account.displayName || account.username}</DropdownMenuLabel>
          <DropdownMenuSeparator />
          <DropdownMenuItem asChild><a href="#profile" aria-current={pathname === '/profile' ? 'page' : undefined}>Profile</a></DropdownMenuItem>
          <DropdownMenuItem asChild><a href="#stats" aria-current={pathname === '/stats' ? 'page' : undefined}>Your stats</a></DropdownMenuItem>
          <DropdownMenuItem asChild><a href="#history" aria-current={pathname === '/history' ? 'page' : undefined}>Game history</a></DropdownMenuItem>
          <DropdownMenuItem asChild><a href="#achievements" aria-current={pathname === '/achievements' ? 'page' : undefined}>Achievements</a></DropdownMenuItem>
          {(!account.confirmationRequired || account.emailConfirmed) && <DropdownMenuItem asChild><a href="#friends" aria-current={pathname === '/friends' ? 'page' : undefined}>Friends</a></DropdownMenuItem>}
          {canReadUsers && <DropdownMenuItem asChild><a href="#admin/users" aria-current={pathname.startsWith('/admin/users') ? 'page' : undefined}>Admin users</a></DropdownMenuItem>}
          <DropdownMenuSeparator />
          <DropdownMenuItem asChild><a href="#support" aria-current={pathname === '/support' ? 'page' : undefined}>Support</a></DropdownMenuItem>
          <DropdownMenuItem asChild><a href="#privacy" aria-current={pathname === '/privacy' ? 'page' : undefined}>Privacy</a></DropdownMenuItem>
          <DropdownMenuItem onSelect={() => void logout()}>Sign out</DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>
      {isLoading && <p role="status">Signing out…</p>}
      {error && <p role="alert">Could not sign out. Try again.</p>}
    </div>
  )
}
