import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { PageHeading } from '@/components/ui/page-heading'
import type { ReactNode } from 'react'
import { readSavedDeal } from '../solo/savedDeal'
import { useGetGameQuery } from '../solo/soloApi'
import type { GameModes } from './modesApi'

function GameCard({ title, description, href }: { title: string; description: string; href: string }) {
  return <Card asChild className="mode-card">
    <article>
      <h3>{title}</h3>
      <p className="mode-card-description">{description}</p>
      <Button asChild><a href={href}>Open {title}</a></Button>
    </article>
  </Card>
}

function GameGroup({ id, title, children }: { id: string; title: string; children: ReactNode }) {
  return <section aria-labelledby={id} className="mode-section">
    <h2 id={id}>{title}</h2>
    <div className="mode-cards">{children}</div>
  </section>
}

export function PlayerHome({ accountId, modes, retryModes }: {
  accountId: string
  modes?: GameModes
  retryModes?: () => void
}) {
  const dealId = readSavedDeal(accountId)
  const { currentData: deal, isError } = useGetGameQuery(dealId, {
    skip: !dealId || !modes?.solo.playable,
    refetchOnMountOrArgChange: true,
  })
  const canResume = modes?.solo.playable && !isError && deal?.outcome === 'inProgress'
  const hasFriendsModes = modes?.sameDealRace.playable || modes?.privateCoop.playable || modes?.sharedBoardCompetition.playable
  const hasRankedModes = modes?.dailySolo?.playable || modes?.weeklySolo?.playable || modes?.rankedRace?.playable

  return <main className="page-shell home-page">
    <PageHeading title="Choose a game" back={false} />
    <Card className="home-quick-play">
      <div>
        <h2>{canResume ? 'Your saved deal' : 'Single Player'}</h2>
        <p>{canResume ? 'Pick up where you left off.' : 'Play at your own pace with draw one or draw three.'}</p>
      </div>
      <div className="actions">
        {canResume && <Button variant="primary" asChild><a href="#solo">Continue playing</a></Button>}
        {modes?.solo.playable ? <>
          <Button variant={canResume ? 'outline' : 'primary'} asChild><a href="#solo/new">{canResume ? 'New game' : 'Play Solitaire'}</a></Button>
          <Button asChild><a href="#challenges">Today’s challenge</a></Button>
        </> : <p role="status">{retryModes ? 'Could not check game availability.' : modes ? 'Single Player is currently unavailable.' : 'Checking game availability…'}</p>}
        {retryModes && <Button onClick={retryModes}>Retry modes</Button>}
      </div>
    </Card>
    <div className="home-history"><Button variant="ghost" asChild><a href="#history">Game history</a></Button></div>
    <div className="home-sections">
      {modes?.sameDealRace.playable && <GameGroup id="solo-games" title="Solo">
        <GameCard title="Bot Exhibition" description="Race a bot on the same deal at your chosen pace." href="#race/bot" />
      </GameGroup>}
      {hasFriendsModes && <GameGroup id="multiplayer-games" title="Play with friends">
        {modes?.privateCoop.playable && <GameCard title="Private co-op" description="Take turns and build the foundations together." href="#coop" />}
        {modes?.sameDealRace.playable && <GameCard title="Player Exhibition" description="Invite a friend and race on separate copies of one deal." href="#race" />}
        {modes?.sharedBoardCompetition.playable && <GameCard title="Shared-board competition" description="Take turns on one board and compete for points." href="#competition" />}
      </GameGroup>}
      {hasRankedModes && <GameGroup id="ranked-games" title="Ranked">
        {modes?.dailySolo?.playable && <GameCard title="Daily Solo" description="Up to three ranked attempts on today’s shared deal." href="#daily" />}
        {modes?.weeklySolo?.playable && <GameCard title="Weekly Solo" description="Play up to five shared deals this week. Your best score counts." href="#weekly" />}
        {modes?.rankedRace?.playable && <GameCard title="Ranked Race" description="Match with another player and compete on the weekly leaderboard." href="#ranked" />}
      </GameGroup>}
    </div>
  </main>
}
