import { api } from '../../../app/api'
import type { ExhibitionCompletion, ExhibitionConfiguration } from '../exhibitionResultTypes'

type Result = ExhibitionConfiguration & ExhibitionCompletion & {
  winner: 'player' | 'bot' | 'opponent' | 'draw'
  decidedBy: string
  playerScore: number | null
  opponent?: string
  opponentScore?: number | null
  botScore?: number | null
  opponentMilliseconds?: number
  botMilliseconds?: number
  playerStatus: string
  opponentStatus?: string
  botStatus?: string
}

export const exhibitionResultsApi = api.injectEndpoints({
  endpoints: (builder) => ({
    exhibitionResults: builder.query<{ games: Result[]; hasMore: boolean }, { accountId: string; page: number; human: boolean }>({
      query: ({ page, human }) => ({ url: human ? 'profile/player-races/' : 'profile/bot-races/', params: { page } }),
    }),
  }),
})

export const { useExhibitionResultsQuery } = exhibitionResultsApi

