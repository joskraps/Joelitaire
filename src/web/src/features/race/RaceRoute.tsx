import { PageHeading } from '@/components/ui/page-heading'
import type { ModeAvailability } from '../home/modesApi'
import { ExhibitionPlay } from './ExhibitionPlay'
import { BotExhibitionSetup } from './BotExhibitionSetup'
import { RaceLobby } from './RaceLobby'
import { inviteCode } from '@/components/ui/room-invitation'
import { useSearchParams } from 'react-router'

export function RaceRoute({ accountId, route, mode, isError }: {
  accountId: string
  route: string
  mode: ModeAvailability | undefined
  isError: boolean
}) {
  const [params] = useSearchParams()
  const invitation = inviteCode(params.get('invite'))
  if (isError || !mode?.playable) {
    return (
      <main className="page-shell">
        <PageHeading title={route.startsWith('#race/bot') ? 'Bot Exhibition' : 'Player Exhibition'} centered />
        <p role="status">{mode || isError ? 'Race is currently unavailable.' : 'Checking game availability…'}</p>
      </main>
    )
  }

  if (route.startsWith('#race/bot/')) {
    return <ExhibitionPlay key={`${accountId}/${route}`} id={route.slice(10)} />
  }
  const playerRace = /^#race\/([a-f0-9-]+)\/play$/i.exec(route)
  if (playerRace) {
    return <ExhibitionPlay key={`${accountId}/${route}`} id={playerRace[1]} human />
  }
  if (route === '#race/bot') {
    return <BotExhibitionSetup key={accountId} accountId={accountId} />
  }
  return <RaceLobby key={accountId + invitation} invitation={invitation} roomId={route.startsWith('#race/') ? route.slice(6) : undefined} />
}
