import type { ModeResults } from './dashboardApi'

export const emptyModeResults: ModeResults = { wins: 0, losses: 0, draws: 0, finished: 0, winRate: null }
export const emptyProfile = {
  solo: emptyModeResults,
  botExhibition: emptyModeResults,
  playerExhibition: emptyModeResults,
}
