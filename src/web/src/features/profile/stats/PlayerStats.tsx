import { AccountPage } from '@/app/AccountPage'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { LoadingState, RetryState } from '@/components/ui/content-state'
import { RankedSoloStats } from './RankedSoloStats'
import { useGetProfileQuery } from './statsApi'
import type { ModeResults } from './statsApi'

const percentage = new Intl.NumberFormat(undefined, { style: 'percent', maximumFractionDigits: 1 })

const modes = [
  { id: 'solo', name: 'Single Player', history: 'solo-history', hasDraws: false },
  { id: 'botExhibition', name: 'Bot Exhibition', history: 'bot-history', hasDraws: true },
  { id: 'playerExhibition', name: 'Player Exhibition', history: 'player-history', hasDraws: true },
] as const

function GameResults({ name, history, result, hasDraws }: {
  name: string
  history: string
  result: Omit<ModeResults, 'draws'> & { draws?: number; abandoned?: number }
  hasDraws: boolean
}) {
  const metrics = [
    { label: 'Finished', value: result.finished },
    { label: 'Wins', value: result.wins },
    { label: 'Losses', value: result.losses },
    ...(hasDraws ? [{ label: 'Draws', value: result.draws }] : []),
    ...(result.abandoned !== undefined ? [{ label: 'Abandoned', value: result.abandoned }] : []),
    { label: 'Win rate', value: result.winRate === null ? '—' : percentage.format(result.winRate) },
  ]

  return <Card asChild className="account-card"><article aria-label={name}>
    <h3>{name}</h3>
    <dl className="stat-values">
      {metrics.map(({ label, value }) => <div key={label}><dt>{label}</dt><dd>{value}</dd></div>)}
    </dl>
    {result.finished === 0 && <p className="account-card-copy mt-auto">No finished games yet.</p>}
    {result.finished > 0 && <Button variant="ghost" asChild><a href={`#history?view=${history}`} aria-label={`View ${name} history`}>View history</a></Button>}
  </article></Card>
}

export function PlayerStats({ accountId }: { accountId: string }) {
  const { currentData, isError, refetch } = useGetProfileQuery(accountId, { refetchOnMountOrArgChange: true })

  return <AccountPage title="Your stats" description="Review your personal results and ranked Solo scores.">
    {isError && <RetryState message="Could not load current results." action="Retry results" onRetry={() => void refetch()} />}
    {!currentData && !isError && <LoadingState message="Loading results…" />}
    {currentData && <>
      <section className="account-section" aria-labelledby="game-results-heading">
        <h2 id="game-results-heading">Game results</h2>
        <div className="account-card-grid">
          {modes.map(({ id, name, history, hasDraws }) => <GameResults key={id} name={name} history={history} result={currentData[id]} hasDraws={hasDraws} />)}
          {currentData.privateCoop && <GameResults name="Private co-op" history="coop-history" result={currentData.privateCoop} hasDraws={false} />}
          {currentData.sharedBoardCompetition && <GameResults name="Shared-board competition" history="competition-history" result={currentData.sharedBoardCompetition} hasDraws />}
        </div>
      </section>
      {currentData.rankedSolo && <section className="account-section" aria-labelledby="ranked-solo-heading">
        <h2 id="ranked-solo-heading">Ranked Solo</h2>
        <div className="account-card-grid">
          <RankedSoloStats name="Daily Solo" period="Today’s" summary={currentData.rankedSolo.daily} />
          <RankedSoloStats name="Weekly Solo" period="This week’s" summary={currentData.rankedSolo.weekly} />
        </div>
      </section>}
    </>}
  </AccountPage>
}
