import { api } from '@/app/api'

export type Badge = {
  id: string
  name: string
  rule: string
  goal: number
  progress: number
  earnedGameId: string | null
  earnedAt: string | null
}

type PlacementAward = {
  mode: 'daily-solo' | 'weekly-solo' | 'ranked-race'
  periodStart: string
  rank: 1 | 2 | 3
}

export const { useGetAchievementsQuery, useGetPlacementAwardsQuery } = api.injectEndpoints({
  endpoints: (builder) => ({
    getPlacementAwards: builder.query<PlacementAward[], string>({
      query: () => 'profile/placement-awards',
      providesTags: ['Profile'],
    }),
    getAchievements: builder.query<Badge[], string>({
      query: () => 'profile/achievements',
      providesTags: ['Profile'],
    }),
  }),
})
