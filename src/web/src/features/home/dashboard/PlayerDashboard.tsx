import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { RankedSoloStats } from './RankedSoloStats'
import { useGetProfileQuery } from './dashboardApi'

const percentage = new Intl.NumberFormat(undefined, { style: 'percent', maximumFractionDigits: 1 })

const modes = [
  { id: 'solo', name: 'Single Player', hasDraws: false },
  { id: 'botExhibition', name: 'Bot Exhibition', hasDraws: true },
  { id: 'playerExhibition', name: 'Player Exhibition', hasDraws: true },
] as const

export function PlayerDashboard({ accountId }: { accountId: string }) {
  const { currentData, isError, refetch } = useGetProfileQuery(accountId, { refetchOnMountOrArgChange: true })

  return (
    <section className="mt-6" aria-labelledby="player-stats">
      <h2 id="player-stats">Your stats</h2>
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
                  <h3 className="font-semibold">{name}</h3>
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
          {currentData.rankedSolo && <>
            <RankedSoloStats name="Daily Solo" period="Today’s" summary={currentData.rankedSolo.daily} />
            <RankedSoloStats name="Weekly Solo" period="This week’s" summary={currentData.rankedSolo.weekly} />
          </>}
        </div>
      )}
    </section>
  )
}
