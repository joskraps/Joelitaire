import type { BoardState } from './boardTypes'

export const initialBoard: BoardState = {
  drawCount: 1,
  wasteCards: [],
  stockCount: 24,
  wasteCount: 0,
  wasteTop: null,
  tableau: [
    [{ rank: 13, suit: 'clubs' }, { rank: 12, suit: 'hearts' }],
    [null, { rank: 1, suit: 'diamonds' }],
    [{ rank: 2, suit: 'hearts' }],
    [], [], [], [],
  ],
  foundations: [null, null, null, null],
}
