import { Button } from '@/components/ui/button'
import { EmptyState, LoadingState, RetryState } from '@/components/ui/content-state'
import { HistoryPagination } from '@/components/ui/history-pagination'
import { Input } from '@/components/ui/input'
import { PageHeading } from '@/components/ui/page-heading'
import { Table } from '@/components/ui/table'
import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { useGetAdminUserQuery, useGetAdminUsersQuery } from './adminUsersApi'

function Directory({ accountId }: { accountId: string }) {
  const [draft, setDraft] = useState('')
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const { currentData, error, isFetching, refetch } = useGetAdminUsersQuery(
    { accountId, search, page }, { refetchOnMountOrArgChange: true },
  )

  if (error && 'status' in error && error.status === 403)
    return <p role="alert">Administrator access is required.</p>

  return <>
    <form className="flex max-w-xl flex-wrap items-end gap-2" onSubmit={event => {
      event.preventDefault()
      const next = draft.trim()
      if (next === search && page === 1) void refetch()
      setSearch(next)
      setPage(1)
    }}>
      <label className="grid min-w-36 flex-1 gap-1 text-sm">
        Username prefix or exact email
        <Input type="search" value={draft} maxLength={256} onChange={event => setDraft(event.target.value)} />
      </label>
      <Button type="submit">Search</Button>
    </form>
    {error ? <RetryState message="Could not load users." action="Retry users" onRetry={() => void refetch()} />
      : isFetching || !currentData ? <LoadingState message="Loading users…" />
      : <>
        {currentData.users.length === 0 ? <EmptyState>No users found.</EmptyState>
          : <Table aria-label="User directory">
            <thead><tr><th scope="col">Username</th><th scope="col">Email confirmed</th></tr></thead>
            <tbody>{currentData.users.map(user => <tr key={user.id}>
              <td><Link className="underline" to={'/admin/users/' + encodeURIComponent(user.id)}>{user.username}</Link></td>
              <td>{user.emailConfirmed ? 'Yes' : 'No'}</td>
            </tr>)}</tbody>
          </Table>}
        {(page > 1 || currentData.hasNext) &&
          <HistoryPagination page={page} hasNext={currentData.hasNext} onChange={setPage} name="User directory pagination" />}
      </>}
  </>
}

function UserDetails({ accountId, id }: { accountId: string; id: string }) {
  const { currentData: user, error, isFetching, refetch } = useGetAdminUserQuery(
    { accountId, id }, { refetchOnMountOrArgChange: true },
  )
  if (error && 'status' in error && error.status === 403)
    return <p role="alert">Administrator access is required.</p>

  return <>
    <Link className="underline" to="/admin/users">Back to users</Link>
    {error ? ('status' in error && error.status === 404 ? <EmptyState>User not found.</EmptyState>
      : <RetryState message="Could not load the user." action="Retry user" onRetry={() => void refetch()} />)
      : isFetching || !user ? <LoadingState message="Loading account…" />
      : <section aria-label="Account information">
        <h2>{user.username}</h2>
        <dl className="grid gap-2">
          <div><dt>Account ID</dt><dd className="break-all">{user.id}</dd></div>
          <div><dt>Email</dt><dd className="break-all">{user.email ?? 'No email assigned'}</dd></div>
          <div><dt>Email confirmed</dt><dd>{user.emailConfirmed ? 'Yes' : 'No'}</dd></div>
          <div><dt>Linked providers</dt><dd>{user.providers.join(', ') || 'None'}</dd></div>
        </dl>
      </section>}
  </>
}

export function AdminUsers({ accountId }: { accountId: string }) {
  const { id } = useParams()
  return <main className="page-shell grid gap-4">
    <PageHeading title={id ? 'User details' : 'User directory'} />
    {id ? <UserDetails accountId={accountId} id={id} /> : <Directory accountId={accountId} />}
  </main>
}
