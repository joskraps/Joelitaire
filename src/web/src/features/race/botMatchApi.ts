import { api } from '../../app/api'
import type { Action, BoardState } from '../gameplay/boardTypes'

type ExhibitionGame = BoardState & {
  version: number
  score: number | null
  canUndo: boolean
}

export type BotDifficulty = 'relaxed' | 'standard' | 'quick'
type BotSettings = { difficulty: BotDifficulty; drawCount: number; countdownMinutes: number | null; guaranteedSolvable: boolean }
export type ExhibitionMatch = {
  id: string
  revision: number | string
  startsAt: string | null
  clockStartedAt?: string | null
  countdownMinutes?: number | null
  deadline: string | null
  serverTime: string
  playerEndedAt: string | null
  playerStatus: string
  opponentScore: number | null
  opponentFoundations: number
  opponentStatus: string
  winner: 'player' | 'opponent' | 'draw' | 'void' | null
  decidedBy: 'points' | 'completion' | null
  game: ExhibitionGame | null
}

type BotMatch = Omit<ExhibitionMatch, 'opponentScore' | 'opponentFoundations' | 'opponentStatus' | 'winner'> & {
  botScore: number | null
  botFoundations: number
  botStatus: string
  winner: 'player' | 'bot' | 'draw' | 'void' | null
}

export function exhibitionSnapshot(match: ExhibitionMatch | BotMatch): ExhibitionMatch {
  if ('opponentScore' in match) return match
  const { botScore, botFoundations, botStatus, winner, ...state } = match
  return { ...state, opponentScore: botScore, opponentFoundations: botFoundations, opponentStatus: botStatus,
    winner: winner === 'bot' ? 'opponent' : winner }
}

function matchUrl(id: string, human: boolean, ranked?: boolean) {
  const encoded = encodeURIComponent(id)
  return ranked ? `race/ranked/${encoded}/match` : human ? `race/rooms/${encoded}/match` : `race/bot/${encoded}`
}

export const botMatchApi = api.injectEndpoints({
  endpoints: (builder) => ({
    startBotMatch: builder.mutation<BotMatch, BotSettings>({
      query: (body) => ({ url: 'race/bot/', method: 'POST', body }),
    }),
    activeBotMatch: builder.query<{ id: string | null }, string>({
      query: () => 'race/bot/active',
    }),
    readBotMatch: builder.query<ExhibitionMatch, { id: string; human: boolean; ranked?: boolean }>({
      query: ({ id, human, ranked }) => matchUrl(id, human, ranked),
      transformResponse: exhibitionSnapshot,
    }),
    markPresence: builder.mutation<void, { id: string; ranked?: boolean }>({
      query: ({ id, ranked }) => ({ url: `${matchUrl(id, true, ranked)}/presence`, method: 'POST', body: {} }),
    }),
    playBotMatch: builder.mutation<ExhibitionMatch, { id: string; human: boolean; ranked?: boolean; commandId: string; expectedVersion: number; move: Action }>({
      query: ({ id, human, ranked, commandId, expectedVersion, move }) => ({
        url: `${matchUrl(id, human, ranked)}/actions`, method: 'POST', body: { ...move, commandId, expectedVersion },
      }),
    }),
  }),
})

export const { useStartBotMatchMutation, useActiveBotMatchQuery, useLazyReadBotMatchQuery, usePlayBotMatchMutation, useMarkPresenceMutation } = botMatchApi
