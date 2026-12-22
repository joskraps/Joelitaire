import { PageHeading } from '@/components/ui/page-heading'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { RankedSoloStats } from './RankedSoloStats'
import { useGetProfileQuery } from './statsApi'

const percentage = new Intl.NumberFormat(undefined, { style: 'percent', maximumFractionDigits: 1 })

const modes = [
  { id: 'solo', name: 'Single Player', hasDraws: false },
  { id: 'botExhibition', name: 'Bot Exhibition', hasDraws: true },
  { id: 'playerExhibition', name: 'Player Exhibition', hasDraws: true },
] as const

export function PlayerStats({ accountId }: { accountId: string }) {
  const { currentData, isError, refetch } = useGetProfileQuery(accountId, { refetchOnMountOrArgChange: true })

  return (
    <main className="page-shell">
      <PageHeading title="Your stats" />
      {isError && (
        <div className="actions mt-3">
          <p role="alert">Could not load current results.</p>
          <Button onClick={() => void refetch()}>Retry results</Button>
        </div>
      )}
      {!currentData && !isError && <p className="mt-3" role="status">Loading results…</p>}
      {currentData && (
        <div className="mode-grid">
          {modes.map(({ id, name, hasDraws }) => {
            const result = currentData[id]
            const stats = [
              { label: 'Finished', value: result.finished },
              { label: 'Wins', value: result.wins },
              { label: 'Losses', value: result.losses },
              ...(hasDraws ? [{ label: 'Draws', value: result.draws }] : []),
              { label: 'Win rate', value: result.winRate === null ? '—' : percentage.format(result.winRate) },
            ]
            return (
              <Card asChild key={id}>
                <article aria-label={name}>
                  <h2 className="font-semibold">{name}</h2>
                  <dl className="grid grid-cols-2 gap-x-3 gap-y-2 tabular-nums">
                    {stats.map(({ label, value }) => (
                      <div key={label}>
                        <dt className="text-sm text-muted-foreground">{label}</dt>
                        <dd className="text-lg font-semibold">{value}</dd>
                      </div>
                    ))}
                  </dl>
                  {result.finished === 0 && <p className="text-sm text-muted-foreground">No finished games yet.</p>}
                </article>
              </Card>
            )
          })}
          {currentData.privateCoop && <Card asChild>
            <article aria-label="Private co-op">
              <h2 className="font-semibold">Private co-op</h2>
              <dl className="grid grid-cols-2 gap-x-3 gap-y-2 tabular-nums">
                {[
                  ['Finished', currentData.privateCoop.finished], ['Wins', currentData.privateCoop.wins],
                  ['Losses', currentData.privateCoop.losses], ['Abandoned', currentData.privateCoop.abandoned],
                  ['Win rate', currentData.privateCoop.winRate === null ? '—' : percentage.format(currentData.privateCoop.winRate)],
                ].map(([label, value]) => <div key={label}><dt className="text-sm text-muted-foreground">{label}</dt>
                  <dd className="text-lg font-semibold">{value}</dd></div>)}
              </dl>
            </article>
          </Card>}
          {currentData.sharedBoardCompetition && <Card asChild>
            <article aria-label="Shared-board competition">
              <h2 className="font-semibold">Shared-board competition</h2>
              <dl className="grid grid-cols-2 gap-x-3 gap-y-2 tabular-nums">
                {[
                  ['Finished', currentData.sharedBoardCompetition.finished], ['Wins', currentData.sharedBoardCompetition.wins],
                  ['Losses', currentData.sharedBoardCompetition.losses], ['Draws', currentData.sharedBoardCompetition.draws],
                  ['Abandoned', currentData.sharedBoardCompetition.abandoned],
                  ['Win rate', currentData.sharedBoardCompetition.winRate === null ? '—' : percentage.format(currentData.sharedBoardCompetition.winRate)],
                ].map(([label, value]) => <div key={label}><dt className="text-sm text-muted-foreground">{label}</dt>
                  <dd className="text-lg font-semibold">{value}</dd></div>)}
              </dl>
            </article>
          </Card>}
          {currentData.rankedSolo && <>
            <RankedSoloStats name="Daily Solo" period="Today’s" summary={currentData.rankedSolo.daily} />
            <RankedSoloStats name="Weekly Solo" period="This week’s" summary={currentData.rankedSolo.weekly} />
          </>}
        </div>
      )}
    </main>
  )
}
