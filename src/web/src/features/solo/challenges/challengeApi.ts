import { api } from '@/app/api'

type ChallengeOverview = {
  name: string
  rule: string
  resetsAt: string
  drawCount: 1 | 3
  activeGameId: string | null
  cleared: boolean
}

export const { useChallengeOverviewQuery, useStartChallengeMutation } = api.injectEndpoints({
  endpoints: builder => ({
    challengeOverview: builder.query<ChallengeOverview, string>({
      query: () => 'solo/challenges',
      providesTags: ['Profile'],
    }),
    startChallenge: builder.mutation<{ gameId: string }, void>({
      query: () => ({ url: 'solo/challenges', method: 'POST' }),
    }),
  }),
})
