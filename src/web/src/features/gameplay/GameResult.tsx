import { Button } from '@/components/ui/button'

export function GameResult({ message, next, results }: {
  message: string
  next?: { label: string } & ({ href: string } | { onClick: () => void })
  results: { label: string; href: string }
}) {
  return <section className="game-result" aria-label="Game result">
    <p role="status">{message}</p>
    <div className="actions">
      {next && ('href' in next
        ? <Button variant="primary" asChild><a href={next.href}>{next.label}</a></Button>
        : <Button variant="primary" onClick={next.onClick}>{next.label}</Button>)}
      <Button asChild><a href={results.href}>{results.label}</a></Button>
    </div>
  </section>
}
