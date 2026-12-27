const classicDeck = { id: 'classic', name: 'Classic' } as const

const illustratedDecks = [
  { id: 'gilded-hour', name: 'Gilded Hour', paper: '#f7efd9' },
  { id: 'moss-and-moon', name: 'Moss & Moon', paper: '#e6eedc' },
  { id: 'signal-city', name: 'Signal City', paper: '#d6f1fa' },
  { id: 'dust-meridian', name: 'Dust Meridian', paper: '#f4e4c6' },
  { id: 'midnight-seance', name: 'Midnight Séance', paper: '#eae0f0' },
  { id: 'pelagic-atlas', name: 'Pelagic Atlas', paper: '#dcefed' },
  { id: 'orbit-59', name: 'Orbit ’59', paper: '#fff3cc' },
  { id: 'petal-parade', name: 'Petal Parade', paper: '#fae4ef' },
  { id: 'dojo-dawn', name: 'Dojo Dawn', paper: '#f1e6d0' },
  { id: 'concrete-rules', name: 'Concrete Rules', paper: '#f3f3f3' },
] as const

export const deckThemes = [classicDeck, ...illustratedDecks]
export type DeckTheme = (typeof deckThemes)[number]
type IllustratedDeck = (typeof illustratedDecks)[number]

export function resolveDeckTheme(id: string | null): DeckTheme {
  return deckThemes.find(deck => deck.id === id) ?? classicDeck
}

export function deckImage(deck: IllustratedDeck, asset: 'back' | 'preview') {
  return asset === 'back' ? `/api/account/deck-themes/${deck.id}/back` : `/deck-themes/${deck.id}-preview.jpg`
}
