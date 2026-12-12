import { api } from '../../../app/api'

export const { useGetLoginProvidersQuery, useCompleteGoogleLoginMutation } = api.injectEndpoints({
  endpoints: (builder) => ({
    getLoginProviders: builder.query<{ google: boolean; googleSignInUrl?: string | null }, void>({
      query: () => 'account/providers',
    }),
    completeGoogleLogin: builder.mutation<{ status: 'signedIn' | 'linked' | 'chooseUsername' | 'linkExisting' }, string | undefined>({
      query: (username) => ({ url: 'account/google/complete', method: 'POST', body: { username } }),
    }),
  }),
})
