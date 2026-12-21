import { api } from '@/app/api'

type Queue = {
  status: 'idle' | 'waiting' | 'ready' | 'match' | 'cooldown'
  matchId?: string
  offerId?: string
  readyUntil?: string
  retryAt?: string
  accepted: boolean
}
type Standing = { rank: number; displayName: string; points: number; wins: number; draws: number; losses: number; isYou: boolean; inPage: boolean }
type Ladder = { week: string; currentWeek: string; resetAt: string; isFinal: boolean; standings: Standing[] }
type History = { games: { id: string; startsAt: string; completedAt: string; result: string; score: number | null }[]; hasMore: boolean }

export const rankedApi = api.injectEndpoints({
  endpoints: (builder) => ({
    rankedQueue: builder.query<Queue, string>({
      query: () => 'race/ranked/queue',
      providesTags: ['RankedQueue'],
    }),
    changeRankedQueue: builder.mutation<Queue, { action: 'join' | 'leave' | 'accept' | 'decline'; offerId?: string }>({
      query: (body) => ({ url: 'race/ranked/queue', method: 'POST', body }),
      invalidatesTags: ['RankedQueue'],
    }),
    rankedStandings: builder.query<Ladder, { accountId: string; week?: string; page: number }>({
      query: ({ week, page }) => ({ url: 'race/ranked/standings', params: { ...(week && { week }), page } }),
    }),
    rankedHistory: builder.query<History, { accountId: string; page: number }>({
      query: ({ page }) => ({ url: 'profile/ranked-races', params: { page } }),
    }),
  }),
})
export const { useRankedQueueQuery, useChangeRankedQueueMutation, useRankedStandingsQuery, useRankedHistoryQuery } = rankedApi
