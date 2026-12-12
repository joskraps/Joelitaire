import { api } from '../../../app/api'

type ScoredGame = { id: string; outcome: 'won' | 'lost'; completedAt: string | null; drawCount: 1 | 3; score: number; timedOut: boolean }

type ScoreConfiguration = {
  drawCount: 1 | 3
  timed: boolean
  timerMinutes: number | null
  scores: ScoredGame[]
}
type TopScoresMode = { mode: string; configurations: ScoreConfiguration[] }

export const { useGetTopScoresQuery } = api.injectEndpoints({
  endpoints: (builder) => ({
    getTopScores: builder.query<TopScoresMode[], string>({
      query: () => 'profile/top-scores',
      providesTags: ['Profile'],
    }),
  }),
})
