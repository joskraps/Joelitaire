import { createApi, fetchBaseQuery } from '@reduxjs/toolkit/query/react'
import type { BaseQueryFn, FetchArgs, FetchBaseQueryError } from '@reduxjs/toolkit/query'

const request = fetchBaseQuery({
  baseUrl: '/api/',
  timeout: 10000,
  prepareHeaders: (headers) => {
    headers.set('X-Joelitaire-Request', '1')
    return headers
  },
})

const baseQuery: BaseQueryFn<string | FetchArgs, unknown, FetchBaseQueryError> = async (args, context, options) => {
  const result = await request(args, context, options)
  if (result.error?.status === 401 && context.endpoint !== 'getSession' && (result.meta?.request.url.includes('/api/solo/') || ((context.endpoint === 'getModes' || context.endpoint === 'getProfile') || context.endpoint === 'getSoloHistory' || context.endpoint === 'getTopScores'))) {
    context.dispatch(api.util.invalidateTags(['Session']))
  }
  if (result.error?.status === 403 && typeof result.error.data === 'object' && result.error.data !== null &&
    'type' in result.error.data && result.error.data.type === 'urn:joelitaire:email-confirmation-required') {
    context.dispatch(api.util.invalidateTags(['Session']))
  }
  return result
}

export const api = createApi({
  reducerPath: 'api',
  baseQuery,
  tagTypes: ['Session', 'Profile', 'RankedQueue'],
  endpoints: () => ({}),
})
