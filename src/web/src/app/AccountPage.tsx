import type { ReactNode } from 'react'
import { useLocation } from 'react-router'
import { PageHeading } from '@/components/ui/page-heading'

const destinations = [
  { path: '/profile', title: 'Profile' },
  { path: '/friends', title: 'Friends' },
  { path: '/achievements', title: 'Achievements' },
  { path: '/stats', title: 'Your stats' },
  { path: '/history', title: 'Game history' },
]

export function AccountPage({ title, description, restricted = false, children }: {
  title: string
  description: string
  restricted?: boolean
  children: ReactNode
}) {
  const { pathname } = useLocation()
  const active = pathname.startsWith('/account/') ? '/profile' : pathname

  return <main className="page-shell account-page">
    <PageHeading title={title} description={description} back={!restricted} />
    {!restricted && <nav className="account-navigation" aria-label="Account pages">
      {destinations.map(({ path, title: label }) => (
        <a key={path} href={`#${path}`} aria-current={active === path ? 'page' : undefined}>{label}</a>
      ))}
    </nav>}
    <div className="account-page-content">{children}</div>
  </main>
}
