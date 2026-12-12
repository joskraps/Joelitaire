export function elapsed(ms: number) {
  const minutes = Math.floor(ms / 60_000)
  return `${minutes}:${((ms % 60_000) / 1000).toFixed(3).padStart(6, '0')}`
}

export function configuration(drawCount: number, minutes: number | null, solvable: boolean, difficulty?: string) {
  const time = minutes === null ? 'Elapsed Time' : `${minutes} min countdown`
  const deal = solvable ? 'Guaranteed Solvable' : 'Random'
  const level = difficulty ? ` · ${difficulty[0].toUpperCase() + difficulty.slice(1)}` : ''
  return `Draw ${drawCount === 3 ? 'Three' : 'One'} · ${time} · ${deal}${level}`
}
