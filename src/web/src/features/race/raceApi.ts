import { api } from '../../app/api'

export type RaceSettings = { drawCount: number; countdownMinutes: number | null; guaranteedSolvable: boolean }
export type RaceRoom = RaceSettings & {
  id: string
  isHost: boolean
  guestJoined: boolean
  hostReady: boolean
  guestReady: boolean
  revision: string
  startsAt: string | null
}

export type LobbyConnection = { id: string; hostMilliseconds: number | null; guestMilliseconds: number | null }

export const raceApi = api.injectEndpoints({
  endpoints: (builder) => ({
    probeLobby: builder.mutation<void, string>({
      query: (id) => ({ url: `race/rooms/${encodeURIComponent(id)}/connection` }),
    }),
    reportLobbyConnection: builder.mutation<LobbyConnection, { id: string; milliseconds: number }>({
      query: ({ id, milliseconds }) => ({
        url: `race/rooms/${encodeURIComponent(id)}/connection`, method: 'POST', params: { milliseconds }, body: {},
      }),
    }),
    raceRoom: builder.query<RaceRoom, string>({ query: (id) => `race/rooms/${encodeURIComponent(id)}` }),
    changeRaceRoom: builder.mutation<RaceRoom, { path: string; method: 'POST' | 'PUT'; body?: RaceSettings }>({
      query: ({ path, method, body }) => ({ url: `race/rooms/${path}`, method, body: body ?? {} }),
    }),
  }),
})

export const { useLazyRaceRoomQuery, useChangeRaceRoomMutation, useProbeLobbyMutation, useReportLobbyConnectionMutation } = raceApi
