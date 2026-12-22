import { Button } from './button'

export function HistoryPagination({ page, hasNext, onChange, name = 'History pagination', previous = 'Previous page', next = 'Next page' }: {
  page: number
  hasNext: boolean
  onChange: (page: number) => void
  name?: string
  previous?: string
  next?: string
}) {
  return <nav className="history-pagination" aria-label={name}>
    <Button className="standings-previous" disabled={page === 1} onClick={() => onChange(page - 1)}>{previous}</Button>
    <span className="standings-period">Page {page}</span>
    <Button className="standings-next" disabled={!hasNext} onClick={() => onChange(page + 1)}>{next}</Button>
  </nav>
}
