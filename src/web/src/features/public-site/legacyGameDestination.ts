export function legacyGameDestination({ search, hash }: Pick<Location, 'search' | 'hash'>) {
  return hash ? '/play/' + search + hash : undefined
}
