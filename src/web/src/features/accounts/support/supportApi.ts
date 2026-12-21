import { api } from '../../../app/api'

export const supportApi = api.injectEndpoints({
  endpoints: builder => ({
    getSupport: builder.query<{ email: string | null; operatorName: string | null }, void>({
      query: () => 'account/support',
    }),
  }),
})

export const { useGetSupportQuery } = supportApi
