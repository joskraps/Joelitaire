import { initialBoard } from '../gameplay/board.fixture'
import type { Game } from './soloApi'

export const initialGame: Game = {
  id: 'solo-test-deal',
  version: 0,
  outcome: 'inProgress',
  canUndo: false,
  deadline: null,
  serverTime: '2026-12-08T12:00:00Z',
  score: 0,
  timedOut: false,
  ...initialBoard,
}
