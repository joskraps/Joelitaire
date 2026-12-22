import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { PageHeading } from '@/components/ui/page-heading'
import { Skeleton } from '@/components/ui/skeleton'
import { useRef } from 'react'
import type { ReactNode } from 'react'
import { ResumeDealLink } from '../solo/ResumeDealLink'
import type { GameModes, ModeAvailability } from './modesApi'

function status(mode?: ModeAvailability) {
  if (!mode) return 'Checking availability…'
  if (!mode.released) return 'Planned'
  return mode.playable ? 'Available' : 'Currently unavailable'
}

function GameGroup({ id, title, children }: { id: string; title: 'Casual' | 'Exhibition' | 'Ranked'; children: ReactNode }) {
  return (
    <section aria-labelledby={id} className="mode-group" data-ranked={title === 'Ranked'}>
      <h3 id={id}>{title}</h3>
      <div className="mode-cards">{children}</div>
    </section>
  )
}

function GameCard({ title, description, children }: { title: string; description: string; children: ReactNode }) {
  return (
    <Card asChild className="mode-card">
      <article>
        <h4>{title}</h4>
        <p className="mode-card-description">{description}</p>
        <div className="mode-card-actions">{children}</div>
      </article>
    </Card>
  )
}

function RankedEmpty({ loading, failed }: { loading: boolean; failed: boolean }) {
  return loading ? <div className="mode-loading" role="status">
    <span>Checking availability…</span>
    <Skeleton className="h-5 w-2/3" />
    <Skeleton className="h-11 w-full" />
  </div> : <p className="mode-empty">{failed ? 'Ranked game availability could not be checked.' : 'No ranked games are currently available.'}</p>
}

export function PlayerHome({ accountId, modes, retryModes }: {
  accountId: string
  modes?: GameModes
  retryModes?: () => void
}) {
  const loading = !modes && !retryModes
  const soloSection = useRef<HTMLElement>(null)
  const multiplayerSection = useRef<HTMLElement>(null)
  function showSection(section: HTMLElement | null) {
    section?.focus({ preventScroll: true })
    section?.scrollIntoView?.({ block: 'start' })
  }
  return (
    <main className="page-shell home-page">
      <PageHeading title="Choose a game" back={false}
        actions={<Button asChild><a href="#history">Game history</a></Button>} />
      {retryModes && (
        <div className="actions mb-5 items-center">
          <p role="alert">Could not check game availability.</p>
          <Button onClick={retryModes}>Retry modes</Button>
        </div>
      )}
      <nav className="mode-jump" aria-label="Game sections">
        <Button onClick={() => showSection(soloSection.current)}>Solo games</Button>
        <Button onClick={() => showSection(multiplayerSection.current)}>Multiplayer games</Button>
      </nav>
      <div className="home-sections">
        <section ref={soloSection} tabIndex={-1} aria-labelledby="solo-games" className="mode-section">
          <h2 id="solo-games">Solo</h2>
          <div className="mode-groups">
            <GameGroup id="solo-casual" title="Casual">
              <GameCard title="Single Player" description="Choose draw one or draw three, with scoring and an optional timer.">
                {modes?.solo.playable ? <>
                  <Button variant="primary" asChild><a href="#solo/new">New game</a></Button>
                  <ResumeDealLink accountId={accountId} />
                </> : <><Button disabled>New game</Button>{modes && <p className="mode-empty">{status(modes.solo)}</p>}</>}
              </GameCard>
              {modes?.solo.playable && (
                <GameCard title="Solo Challenges" description="Play a different goal each day and earn badges.">
                  <Button variant="primary" asChild><a href="#challenges">Today’s challenge</a></Button>
                </GameCard>
              )}
              {modes?.sameDealRace.playable && (
                <GameCard title="Bot Exhibition" description="Race a bot on the same deal. Choose your opponent’s pace.">
                  <Button variant="primary" asChild><a href="#race/bot">Bot Exhibition setup</a></Button>
                </GameCard>
              )}
            </GameGroup>
            <GameGroup id="solo-ranked" title="Ranked">
              {modes?.dailySolo?.playable && (
                <GameCard title="Daily Solo" description="One attempt on the same verified-solvable board each day.">
                  <Button variant="primary" asChild><a href="#daily">Daily Solo ladder</a></Button>
                </GameCard>
              )}
              {modes?.weeklySolo?.playable && (
                <GameCard title="Weekly Solo" description="Play up to five ranked deals each week. Your best score counts.">
                  <Button variant="primary" asChild><a href="#weekly">Weekly Solo ladder</a></Button>
                </GameCard>
              )}
              {!modes?.dailySolo?.playable && !modes?.weeklySolo?.playable && <RankedEmpty loading={loading} failed={!!retryModes} />}
            </GameGroup>
          </div>
        </section>
        <section ref={multiplayerSection} tabIndex={-1} aria-labelledby="multiplayer-games" className="mode-section border-t border-border pt-6">
          <h2 id="multiplayer-games">Multiplayer</h2>
          <div className="mode-groups">
            <GameGroup id="multiplayer-exhibition" title="Exhibition">
              {modes?.sameDealRace.playable && (
                <GameCard title="Player Exhibition" description="Invite a friend and race on separate copies of the same deal.">
                  <Button variant="primary" asChild><a href="#race">Player Exhibition lobby</a></Button>
                </GameCard>
              )}
              <GameCard title="Private co-op" description="Take turns on a shared board and complete the foundations together.">
                {modes?.privateCoop.playable
                  ? <Button variant="primary" asChild><a href="#coop">Private co-op rooms</a></Button>
                  : <><Button disabled>Create private room</Button>{modes && <p className="mode-empty">{status(modes.privateCoop)}.</p>}</>}
              </GameCard>
              {modes?.sharedBoardCompetition.playable && <GameCard title="Shared-board competition" description="Take turns on one board and compete for points.">
                <Button variant="primary" asChild><a href="#competition">Competition rooms</a></Button>
              </GameCard>}
              {(!modes?.sharedBoardCompetition.playable || !modes?.sameDealRace.playable) && <div className="mode-empty">
                <h4 className="font-semibold mb-1">Future modes</h4>
                <ul className="grid gap-1">
                  {!modes?.sharedBoardCompetition.playable && <li>Shared-board competition{modes && ' · ' + status(modes.sharedBoardCompetition)}</li>}
                  {!modes?.sameDealRace.playable && <li>Same-deal race{modes && ' · ' + status(modes.sameDealRace)}</li>}
                </ul>
              </div>}
            </GameGroup>
            <GameGroup id="multiplayer-ranked" title="Ranked">
              {modes?.rankedRace?.playable ? (
                <GameCard title="Ranked Race" description="Match with another player and compete on the weekly leaderboard.">
                  <Button variant="primary" asChild><a href="#ranked">Ranked Race ladder</a></Button>
                </GameCard>
              ) : <RankedEmpty loading={loading} failed={!!retryModes} />}
            </GameGroup>
          </div>
        </section>
      </div>
    </main>
  )
}
