import { api } from '@/app/api'
import type { Action, BoardState } from '../gameplay/boardTypes'

export type CoopAction = Action | { action: 'ready' | 'unready' | 'start' | 'pass' | 'withdraw' | 'leave' }
export type CoopCommand = CoopAction & { commandId: string; expectedVersion: number }
export type CoopRoom = {
  id: string
  version: number
  status: 'lobby' | 'playing' | 'won' | 'lost' | 'draw' | 'abandoned' | 'cancelled'
  isHost: boolean
  guestJoined: boolean
  hostReady: boolean
  guestReady: boolean
  yourTurn: boolean
  partnerConnected: boolean
  youConcede: boolean
  partnerConcedes: boolean
  game: BoardState | null
  yourScore?: number | null
  opponentScore?: number | null
  decidedBy?: string | null
}
type CoopHistory = { games: { id: string; completedAt: string; outcome: 'won' | 'lost' | 'draw' | 'abandoned'; yourScore?: number; opponentScore?: number; decidedBy?: string }[]; hasMore: boolean }
type RoomKey = { id: string; competitive?: boolean }
const path = (competitive?: boolean) => competitive ? 'competition' : 'coop'

export const { useCoopRoomsQuery, useCreateCoopMutation, useJoinCoopMutation, useLazyReadCoopQuery,
  useCoopPresenceMutation, useCoopActionMutation, useCoopHistoryQuery } = api.injectEndpoints({
  endpoints: builder => ({
    coopRooms: builder.query<string[], { accountId: string; competitive?: boolean }>({ query: ({ competitive }) => path(competitive) + '/', providesTags: ['Profile'] }),
    createCoop: builder.mutation<CoopRoom, boolean>({ query: competitive => ({ url: path(competitive) + '/', method: 'POST' }) }),
    joinCoop: builder.mutation<CoopRoom, RoomKey>({ query: ({ id, competitive }) => ({ url: `${path(competitive)}/${id}/join`, method: 'POST' }) }),
    readCoop: builder.query<CoopRoom, RoomKey>({ query: ({ id, competitive }) => `${path(competitive)}/${id}` }),
    coopPresence: builder.mutation<CoopRoom, RoomKey>({ query: ({ id, competitive }) => ({ url: `${path(competitive)}/${id}/presence`, method: 'POST' }) }),
    coopAction: builder.mutation<CoopRoom, RoomKey & { command: CoopCommand }>({
      query: ({ id, command, competitive }) => ({ url: `${path(competitive)}/${id}/actions`, method: 'POST', body: command }),
    }),
    coopHistory: builder.query<CoopHistory, { accountId: string; page: number; competitive?: boolean }>({
      query: ({ page, competitive }) => ({ url: 'profile/' + path(competitive) + '-history', params: { page } }), providesTags: ['Profile'],
    }),
  }),
})
