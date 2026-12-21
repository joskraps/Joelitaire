export type Suit = 'clubs' | 'diamonds' | 'hearts' | 'spades'
export type Card = { suit: Suit; rank: number }
export type Pile = { pile: 'tableau' | 'foundation'; index: number } | { pile: 'waste'; index?: never }

export type BoardState = {
  drawCount: 1 | 3
  wasteCards: Card[]
  stockCount: number
  wasteCount: number
  wasteTop: Card | null
  tableau: (Card | null)[][]
  foundations: (Card | null)[]
}

export type Action =
  | { action: 'draw' | 'recycle' | 'undo' | 'concede' }
  | { action: 'flip'; from: { pile: 'tableau'; index: number } }
  | { action: 'move'; from: Pile; to: Pile; count: number }
