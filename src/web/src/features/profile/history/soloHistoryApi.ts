import { api } from '../../../app/api'

type HistoryEntry = { id: string; outcome: 'won' | 'lost'; completedAt: string | null; drawCount: 1 | 3; score: number | null; timedOut: boolean }
type SoloHistory = { games: HistoryEntry[]; hasMore: boolean }

export const { useGetSoloHistoryQuery } = api.injectEndpoints({
  endpoints: (builder) => ({
    getSoloHistory: builder.query<SoloHistory, { accountId: string; page: number }>({
      query: ({ page }) => ({ url: 'profile/solo-history', params: { page } }),
      providesTags: ['Profile'],
    }),
  }),
})
