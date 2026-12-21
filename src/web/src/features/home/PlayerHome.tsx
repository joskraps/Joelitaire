import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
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
    <section aria-labelledby={id} className="grid content-start gap-3">
      <h4 id={id} className="text-lg font-semibold">{title}</h4>
      {children}
    </section>
  )
}

function GameCard({ title, children }: { title: string; children: ReactNode }) {
  return (
    <Card asChild>
      <article>
        <h5 className="font-semibold">{title}</h5>
        {children}
      </article>
    </Card>
  )
}

export function PlayerHome({ accountId, modes, retryModes }: {
  accountId: string
  modes?: GameModes
  retryModes?: () => void
}) {
  const rankedStatus = modes ? 'No ranked games are currently available.' : 'Checking availability…'

  return (
    <main className="page-shell">
      {retryModes && (
        <div className="actions">
          <p role="alert">Could not check game availability.</p>
          <Button onClick={retryModes}>Retry modes</Button>
        </div>
      )}
      <section className="mt-4 grid gap-6" aria-labelledby="choose-game">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h2 id="choose-game">Choose a game</h2>
          <Button asChild><a href="#history">Game history</a></Button>
        </div>

        <section aria-labelledby="solo-games" className="grid gap-4 border-t border-border pt-4">
          <h3 id="solo-games" className="text-2xl font-semibold">Solo</h3>
          <div className="grid gap-5 sm:grid-cols-2">
            <GameGroup id="solo-casual" title="Casual">
              <GameCard title="Single Player">
                <p>Choose draw one or draw three, with scoring and an optional timer.</p>
                {modes?.solo.playable ? (
                  <div className="actions">
                    <Button variant="primary" asChild><a href="#solo/new">New game</a></Button>
                    <ResumeDealLink accountId={accountId} />
                  </div>
                ) : <><Button disabled>New game</Button>{modes && <p>{status(modes.solo)}</p>}</>}
              </GameCard>
              {modes?.solo.playable && (
                <GameCard title="Solo Challenges">
                  <p>Play a different goal each day and earn badges.</p>
                  <Button asChild><a href="#challenges">Today’s challenge</a></Button>
                </GameCard>
              )}
              {modes?.sameDealRace.playable && (
                <GameCard title="Bot Exhibition">
                  <Button asChild><a href="#race/bot">Bot Exhibition setup</a></Button>
                </GameCard>
              )}
            </GameGroup>
            <GameGroup id="solo-ranked" title="Ranked">
              {modes?.dailySolo?.playable && (
                <GameCard title="Daily Solo">
                  <Button asChild><a href="#daily">Daily Solo ladder</a></Button>
                </GameCard>
              )}
              {modes?.weeklySolo?.playable && (
                <GameCard title="Weekly Solo">
                  <Button asChild><a href="#weekly">Weekly Solo ladder</a></Button>
                </GameCard>
              )}
              {!modes?.dailySolo?.playable && !modes?.weeklySolo?.playable && (
                <p className="text-sm text-muted-foreground">{rankedStatus}</p>
              )}
            </GameGroup>
          </div>
        </section>

        <section aria-labelledby="multiplayer-games" className="grid gap-4 border-t border-border pt-4">
          <h3 id="multiplayer-games" className="text-2xl font-semibold">Multiplayer</h3>
          <div className="grid gap-5 sm:grid-cols-2">
            <GameGroup id="multiplayer-exhibition" title="Exhibition">
              {modes?.sameDealRace.playable && (
                <GameCard title="Player Exhibition">
                  <Button asChild><a href="#race">Player Exhibition lobby</a></Button>
                </GameCard>
              )}
              <GameCard title="Private co-op">
                <p>Take turns on a shared board.{modes && ' ' + status(modes.privateCoop) + '.'}</p>
                {modes?.privateCoop.playable
                  ? <Button asChild><a href="#coop">Private co-op rooms</a></Button>
                  : <Button disabled>Create private room</Button>}
              </GameCard>
              {modes?.sharedBoardCompetition.playable && <GameCard title="Shared-board competition">
                <p>Take turns on one board and compete for points.</p>
                <Button asChild><a href="#competition">Competition rooms</a></Button>
              </GameCard>}
              {(!modes?.sharedBoardCompetition.playable || !modes?.sameDealRace.playable) && <div className="grid gap-1 text-sm text-muted-foreground">
                <h5 className="font-semibold">Future modes</h5>
                <ul>
                  {!modes?.sharedBoardCompetition.playable && <li>Shared-board competition{modes && ' · ' + status(modes.sharedBoardCompetition)}</li>}
                  {!modes?.sameDealRace.playable && <li>Same-deal race{modes && ' · ' + status(modes.sameDealRace)}</li>}
                </ul>
              </div>}
            </GameGroup>
            <GameGroup id="multiplayer-ranked" title="Ranked">
              {modes?.rankedRace?.playable ? (
                <GameCard title="Ranked Race">
                  <Button asChild><a href="#ranked">Ranked Race ladder</a></Button>
                </GameCard>
              ) : <p className="text-sm text-muted-foreground">{rankedStatus}</p>}
            </GameGroup>
          </div>
        </section>
      </section>
    </main>
  )
}
