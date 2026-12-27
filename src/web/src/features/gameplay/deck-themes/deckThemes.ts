const classicDeck = { id: 'classic', name: 'Classic' } as const

const illustratedDecks = [
  { id: 'gilded-hour', name: 'Gilded Hour', paper: '#f5eedb', ink: '#292315', red: '#912d33' },
  { id: 'moss-and-moon', name: 'Moss & Moon', paper: '#e6eedc', ink: '#243e32', red: '#913d2c' },
  { id: 'signal-city', name: 'Signal City', paper: '#101b29', ink: '#54e6ff', red: '#ff7496' },
  { id: 'dust-meridian', name: 'Dust Meridian', paper: '#dfc69f', ink: '#322a1c', red: '#84262a' },
  { id: 'midnight-seance', name: 'Midnight Séance', paper: '#eae0f0', ink: '#21172d', red: '#8a2445' },
  { id: 'pelagic-atlas', name: 'Pelagic Atlas', paper: '#eee4cc', ink: '#183b54', red: '#9a2937' },
  { id: 'orbit-59', name: 'Orbit ’59', paper: '#fff3cc', ink: '#175467', red: '#a7352a' },
  { id: 'petal-parade', name: 'Petal Parade', paper: '#fae4ef', ink: '#5b3d80', red: '#a33c53' },
  { id: 'dojo-dawn', name: 'Dojo Dawn', paper: '#f2ead8', ink: '#203b56', red: '#aa332a' },
  { id: 'concrete-rules', name: 'Concrete Rules', paper: '#fafafa', ink: '#101010', red: '#ae241a' },
  { id: 'circuit-sovereigns', name: 'Circuit Sovereigns', paper: '#101925', ink: '#58e4ff', red: '#ff7597' },
  { id: 'amber-caravan', name: 'Amber Caravan', paper: '#f4e2ba', ink: '#215453', red: '#9b3329' },
  { id: 'briar-court', name: 'Briar Court', paper: '#efe2cc', ink: '#253e2e', red: '#93293a' },
  { id: 'copper-foundry', name: 'Copper Foundry', paper: '#eee0ce', ink: '#382d25', red: '#9d3d25' },
  { id: 'frostbound', name: 'Frostbound', paper: '#eaf1f5', ink: '#233f61', red: '#a32646' },
  { id: 'ink-and-lantern', name: 'Ink & Lantern', paper: '#f5eddf', ink: '#2c3d51', red: '#94312b' },
  { id: 'kinetic-garden', name: 'Kinetic Garden', paper: '#fff1db', ink: '#693876', red: '#a72d55' },
  { id: 'mesa-afterglow', name: 'Mesa Afterglow', paper: '#f1e5ed', ink: '#365638', red: '#993b2f' },
  { id: 'porcelain-tide', name: 'Porcelain Tide', paper: '#f7f2e7', ink: '#1a468c', red: '#a62e25' },
  { id: 'velvet-carnival', name: 'Velvet Carnival', paper: '#f5e8cb', ink: '#174c5d', red: '#8f233e' },
  { id: 'arcade-afterlife', name: 'Arcade Afterlife', paper: '#1c132d', ink: '#c6a8ff', red: '#ff82b1' },
  { id: 'cloud-monastery', name: 'Cloud Monastery', paper: '#edf0f2', ink: '#365471', red: '#853c64' },
  { id: 'coral-kingdom', name: 'Coral Kingdom', paper: '#0b2427', ink: '#61ebdd', red: '#ff8f8d' },
  { id: 'harvest-moon', name: 'Harvest Moon', paper: '#f4e1c5', ink: '#2a513b', red: '#96372e' },
  { id: 'lunar-embassy', name: 'Lunar Embassy', paper: '#121b31', ink: '#c1d6ff', red: '#f5a1a5' },
  { id: 'marble-forum', name: 'Marble Forum', paper: '#f4ecdd', ink: '#292d33', red: '#9c352b' },
  { id: 'obsidian-bloom', name: 'Obsidian Bloom', paper: '#181822', ink: '#66e2ba', red: '#ff7ca2' },
  { id: 'paper-aviary', name: 'Paper Aviary', paper: '#fcf2e7', ink: '#234c95', red: '#ac283f' },
  { id: 'sandstone-atlas', name: 'Sandstone Atlas', paper: '#f0dfc1', ink: '#4a3864', red: '#9a352f' },
  { id: 'woven-reverie', name: 'Woven Reverie', paper: '#f6eee0', ink: '#215659', red: '#a03249' },
] as const

const deckNameOrder = new Intl.Collator('en', { sensitivity: 'base' })
export const deckThemes = [classicDeck, ...illustratedDecks].sort((a, b) => deckNameOrder.compare(a.name, b.name))
export type DeckTheme = (typeof deckThemes)[number]
export type IllustratedDeck = (typeof illustratedDecks)[number]

export function resolveDeckTheme(id: string | null): DeckTheme {
  return deckThemes.find(deck => deck.id === id) ?? classicDeck
}

export function deckImage(deck: IllustratedDeck, asset: 'back' | 'faces' | 'preview') {
  return asset === 'preview' ? `/deck-themes/${deck.id}-preview.jpg` : `/api/account/deck-themes/${deck.id}/${asset}`
}
