import { api } from '../../../app/api'
import type { ExhibitionCompletion, ExhibitionConfiguration } from '../exhibitionResultTypes'

export const { useFastestExhibitionResultsQuery } = api.injectEndpoints({
  endpoints: (builder) => ({
    fastestExhibitionResults: builder.query<(ExhibitionConfiguration & { times: ExhibitionCompletion[] })[], { accountId: string; human: boolean }>({
      query: ({ human }) => human ? 'profile/player-races/fastest' : 'profile/bot-races/fastest',
    }),
  }),
})
