import { api } from '../../app/api'

export type ModeAvailability = { enabled: boolean; released: boolean; playable: boolean }

export type GameModes = {
  solo: ModeAvailability
  dailySolo?: ModeAvailability
  weeklySolo?: ModeAvailability
  privateCoop: ModeAvailability
  sharedBoardCompetition: ModeAvailability
  rankedRace?: ModeAvailability
  sameDealRace: ModeAvailability
}

const modesApi = api.injectEndpoints({
  endpoints: (builder) => ({
    getModes: builder.query<GameModes, string>({
      query: () => 'modes',
    }),
  }),
})

export const { useGetModesQuery } = modesApi
