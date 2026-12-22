import { Button } from './button'

export function PeriodNavigation({ unit, label, current, onChange }: {
  unit: 'day' | 'week'
  label: string
  current: boolean
  onChange: (delta: number) => void
}) {
  return <nav className="standings-navigation" aria-label="Standings period">
    <Button className="standings-previous" onClick={() => onChange(-1)}>Previous {unit}</Button>
    <span className="standings-period">{label}</span>
    <Button className="standings-next" disabled={current} onClick={() => onChange(1)}>Next {unit}</Button>
  </nav>
}

export function StandingsPagination({ page, hasNext, onChange }: {
  page: number
  hasNext: boolean
  onChange: (page: number) => void
}) {
  if (page === 1 && !hasNext) return null
  return <nav className="standings-navigation standings-pagination" aria-label="Standings pagination">
    <Button className="standings-previous" disabled={page === 1} onClick={() => onChange(page - 1)}>Previous page</Button>
    <span className="standings-period">Page {page}</span>
    <Button className="standings-next" disabled={!hasNext} onClick={() => onChange(page + 1)}>Next page</Button>
  </nav>
}
