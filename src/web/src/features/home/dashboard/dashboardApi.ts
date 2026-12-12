import { api } from '../../../app/api'

export type ModeResults = { wins: number; losses: number; draws: number; finished: number; winRate: number | null }

export const { useGetProfileQuery } = api.injectEndpoints({
  endpoints: (builder) => ({
    getProfile: builder.query<{ solo: ModeResults; botExhibition: ModeResults; playerExhibition: ModeResults }, string>({
      query: () => 'profile',
      providesTags: ['Profile'],
    }),
  }),
})
