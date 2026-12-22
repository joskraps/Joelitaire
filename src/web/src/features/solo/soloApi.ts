import { api } from '../../app/api'

import type { Action, BoardState } from '../gameplay/boardTypes'

export type GameOptions = { drawCount: 1 | 3; timerMinutes: number | null }

export type Game = BoardState & {
  id: string
  version: number
  outcome: 'inProgress' | 'won' | 'lost'
  canUndo: boolean
  deadline: string | null
  timerMinutes?: number | null
  serverTime: string
  score: number | null
  timedOut: boolean
  dailyAttempt?: number | null
  dailyPractice?: boolean
  challenge?: { name: string; rule: string; progress: number; goal: number; allowRecycle: boolean } | null
}

export type ReceivedGame = Game & { receivedAt: number }

function receiveGame(game: Game): ReceivedGame {
  return { ...game, receivedAt: Date.now() }
}

export const soloApi = api.injectEndpoints({
  endpoints: (builder) => ({
    getGame: builder.query<ReceivedGame, string>({
      query: (id) => `solo/${id}`,
      transformResponse: receiveGame,
    }),
    createGame: builder.mutation<ReceivedGame, GameOptions>({
      query: (body) => ({ url: 'solo/', method: 'POST', body }),
      transformResponse: receiveGame,
    }),
    playAction: builder.mutation<ReceivedGame, { id: string; commandId: string; expectedVersion: number; move: Action }>({
      query: ({ id, commandId, expectedVersion, move }) => ({
        url: `solo/${id}/actions`,
        method: 'POST',
        body: { ...move, commandId, expectedVersion },
      }),
      transformResponse: receiveGame,
      invalidatesTags: (game) => game && game.outcome !== 'inProgress' ? ['Profile'] : [],
    }),
  }),
})

export const { useGetGameQuery, useCreateGameMutation, usePlayActionMutation } = soloApi
