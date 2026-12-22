import { createApi, fetchBaseQuery } from '@reduxjs/toolkit/query/react'
import type { BaseQueryFn, FetchArgs, FetchBaseQueryError } from '@reduxjs/toolkit/query'

import { prepareRequestHeaders, requestTimeout } from './request'

const publicEndpoints = new Set(['getSession', 'authenticate', 'getLoginProviders', 'completeExternalLogin', 'measureServerLatency', 'getSupport'])

const request = fetchBaseQuery({
  baseUrl: '/api/',
  timeout: requestTimeout,
  prepareHeaders: prepareRequestHeaders,
})

const baseQuery: BaseQueryFn<string | FetchArgs, unknown, FetchBaseQueryError> = async (args, context, options) => {
  const result = await request(args, context, options)
  if (result.error?.status === 401 && !publicEndpoints.has(context.endpoint)) {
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
  tagTypes: ['Session', 'Profile', 'RankedQueue', 'Social'],
  endpoints: () => ({}),
})
