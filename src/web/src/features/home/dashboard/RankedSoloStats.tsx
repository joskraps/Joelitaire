import { Card } from '@/components/ui/card'
import type { RankedSoloModeSummary } from './dashboardApi'

export function RankedSoloStats({ name, period, summary }: { name: string; period: string; summary: RankedSoloModeSummary }) {
  return (
    <Card asChild>
      <article aria-label={name}>
        <h3 className="font-semibold">{name}</h3>
        <dl className="grid grid-cols-2 gap-x-3 gap-y-2 tabular-nums">
          <div><dt>{period} high score</dt><dd>{summary.current?.score ?? '—'}</dd></div>
          <div><dt>{period} rank</dt><dd>{summary.current?.rank ?? '—'}</dd></div>
          <div><dt>All-time high score</dt><dd>{summary.allTime?.score ?? '—'}</dd></div>
          <div><dt>All-time rank</dt><dd>{summary.allTime?.rank ?? '—'}</dd></div>
        </dl>
      </article>
    </Card>
  )
}
