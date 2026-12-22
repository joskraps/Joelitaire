import { PageHeading } from '@/components/ui/page-heading'
import { useNavigate } from 'react-router'
import { Button } from '@/components/ui/button'
import type { ModeAvailability } from '../home/modesApi'
import { Solo } from './Solo'

export function SoloRoute({ accountId, route, mode, isError, retryModes }: {
  accountId: string
  route: string
  mode: ModeAvailability | undefined
  isError: boolean
  retryModes: () => void
}) {
  const navigate = useNavigate()
  if (!isError && mode?.playable) {
    const newDeal = route === '#solo/new'
    return <Solo key={accountId} accountId={accountId} newDeal={newDeal}
      onDealStarted={newDeal ? () => void navigate('/solo', { replace: true }) : undefined} />
  }
  return (
    <main className="page-shell">
      <PageHeading title="Single Player" centered />
      {isError ? (
        <div className="actions">
          <p role="alert">Could not check game availability.</p>
          <Button onClick={() => void retryModes()}>Retry modes</Button>
        </div>
      ) : <p role="status">{mode ? 'Solo is currently unavailable.' : 'Checking game availability…'}</p>}
    </main>
  )
}
