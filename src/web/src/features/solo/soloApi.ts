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
}

export const soloApi = api.injectEndpoints({
  endpoints: (builder) => ({
    getGame: builder.query<Game, string>({
      query: (id) => `solo/${id}`,
    }),
    createGame: builder.mutation<Game, GameOptions>({
      query: (body) => ({ url: 'solo/', method: 'POST', body }),
    }),
    playAction: builder.mutation<Game, { id: string; commandId: string; expectedVersion: number; move: Action }>({
      query: ({ id, commandId, expectedVersion, move }) => ({
        url: `solo/${id}/actions`,
        method: 'POST',
        body: { ...move, commandId, expectedVersion },
      }),
      invalidatesTags: (game) => game && game.outcome !== 'inProgress' ? ['Profile'] : [],
    }),
  }),
})

export const { useGetGameQuery, useCreateGameMutation, usePlayActionMutation } = soloApi
