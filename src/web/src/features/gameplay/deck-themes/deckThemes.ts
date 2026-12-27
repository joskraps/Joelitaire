const classicDeck = { id: 'classic', name: 'Classic' } as const

const illustratedDecks = [
  { id: 'gilded-hour', name: 'Gilded Hour', paper: '#f7efd9', ink: '#292315', red: '#912d33' },
  { id: 'moss-and-moon', name: 'Moss & Moon', paper: '#e6eedc', ink: '#243e32', red: '#913d2c' },
  { id: 'signal-city', name: 'Signal City', paper: '#101b29', ink: '#54e6ff', red: '#ff7496' },
  { id: 'dust-meridian', name: 'Dust Meridian', paper: '#f4e4c6', ink: '#322a1c', red: '#972c31' },
  { id: 'midnight-seance', name: 'Midnight Séance', paper: '#eae0f0', ink: '#21172d', red: '#8a2445' },
  { id: 'pelagic-atlas', name: 'Pelagic Atlas', paper: '#dcefed', ink: '#183b54', red: '#9a2937' },
  { id: 'orbit-59', name: 'Orbit ’59', paper: '#fff3cc', ink: '#175467', red: '#a7352a' },
  { id: 'petal-parade', name: 'Petal Parade', paper: '#fae4ef', ink: '#5b3d80', red: '#a33c53' },
  { id: 'dojo-dawn', name: 'Dojo Dawn', paper: '#f1e6d0', ink: '#203b56', red: '#aa332a' },
  { id: 'concrete-rules', name: 'Concrete Rules', paper: '#f3f3f3', ink: '#101010', red: '#ae241a' },
] as const

export const deckThemes = [classicDeck, ...illustratedDecks]
export type DeckTheme = (typeof deckThemes)[number]
export type IllustratedDeck = (typeof illustratedDecks)[number]

export function resolveDeckTheme(id: string | null): DeckTheme {
  return deckThemes.find(deck => deck.id === id) ?? classicDeck
}

export function deckImage(deck: IllustratedDeck, asset: 'back' | 'faces' | 'preview') {
  return asset === 'preview' ? `/deck-themes/${deck.id}-preview.jpg` : `/api/account/deck-themes/${deck.id}/${asset}`
}
