import { api } from '@/app/api'

type Standing = { rank: number; score: number; displayName: string; isYou: boolean; inPage: boolean; solveAttempt?: number | null }
type WeeklyOverview = {
  week: string
  currentWeek: string
  resetAt: string
  activeIsDaily?: boolean
  activeGameId: string | null
  attemptsRemaining: number
  solved?: boolean
  practiceGameId?: string | null
  standings: Standing[]
}

type WeeklyHistory = {
  games: { id: string; rankedPeriodStart: string; completedAt: string; outcome: string; timedOut: boolean; score: number | null; dailyAttempt?: number | null }[]
  hasMore: boolean
}

const weeklyApi = api.injectEndpoints({
  endpoints: (builder) => ({
    weeklyOverview: builder.query<WeeklyOverview, { accountId: string; week?: string; page: number; daily?: boolean }>({
      query: ({ week, page, daily }) => ({ url: `solo/${daily ? 'daily' : 'weekly'}/`, params: { ...(week && { week }), page } }),
      providesTags: ['Profile'],
    }),
    startWeekly: builder.mutation<{ gameId: string; isDaily?: boolean }, { daily: boolean; practice?: boolean }>({
      query: ({ daily, practice }) => ({ url: `solo/${daily ? 'daily' : 'weekly'}/${practice ? 'practice' : ''}`, method: 'POST' }),
      invalidatesTags: ['Profile'],
    }),
    weeklyHistory: builder.query<WeeklyHistory, { accountId: string; page: number; daily?: boolean }>({
      query: ({ page, daily }) => ({ url: `profile/${daily ? 'daily' : 'weekly'}-solo`, params: { page } }),
      providesTags: ['Profile'],
    }),
  }),
})

export const { useWeeklyOverviewQuery, useStartWeeklyMutation, useWeeklyHistoryQuery } = weeklyApi
