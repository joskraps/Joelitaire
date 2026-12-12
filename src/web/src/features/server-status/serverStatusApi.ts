import { api } from '@/app/api'

const serverStatusApi = api.injectEndpoints({
  endpoints: (builder) => ({
    measureServerLatency: builder.mutation<number, void>({
      async queryFn(_arg, _api, _options, baseQuery) {
        const started = performance.now()
        const result = await baseQuery({ url: 'status', cache: 'no-store', timeout: 5000 })
        if (result.error) return { error: result.error }
        if (typeof result.data !== 'object' || result.data === null ||
          !('status' in result.data) || result.data.status !== 'available') {
          return { error: { status: 'CUSTOM_ERROR', error: 'Unexpected server status' } }
        }
        return { data: Math.round(performance.now() - started) }
      },
    }),
  }),
})

export const { useMeasureServerLatencyMutation } = serverStatusApi
