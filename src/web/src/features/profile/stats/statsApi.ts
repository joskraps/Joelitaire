import { api } from '../../../app/api'

export type ModeResults = { wins: number; losses: number; draws: number; finished: number; winRate: number | null }
export type CoopResults = Omit<ModeResults, 'draws'> & { abandoned: number }

type RankedSoloResult = { score: number; rank: number }
export type RankedSoloModeSummary = { current: RankedSoloResult | null; allTime: RankedSoloResult | null }

export const { useGetProfileQuery } = api.injectEndpoints({
  endpoints: (builder) => ({
    getProfile: builder.query<{ solo: ModeResults; botExhibition: ModeResults; playerExhibition: ModeResults; privateCoop?: CoopResults; sharedBoardCompetition?: ModeResults & { abandoned: number }; rankedSolo?: { daily: RankedSoloModeSummary; weekly: RankedSoloModeSummary } }, string>({
      query: () => 'profile',
      providesTags: ['Profile'],
    }),
  }),
})
