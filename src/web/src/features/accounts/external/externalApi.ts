import { api } from '../../../app/api'

export type LoginProvider = 'google' | 'amazon' | 'apple'

type LoginProviders = {
  google: boolean
  googleSignInUrl?: string | null
  amazon?: boolean
  amazonSignInUrl?: string | null
  apple?: boolean
  appleSignInUrl?: string | null
}

type LoginResult = { status: 'signedIn' | 'linked' | 'chooseUsername' | 'linkExisting' }

export const { useGetLoginProvidersQuery, useCompleteExternalLoginMutation } = api.injectEndpoints({
  endpoints: (builder) => ({
    getLoginProviders: builder.query<LoginProviders, void>({
      query: () => 'account/providers',
    }),
    completeExternalLogin: builder.mutation<LoginResult, { provider: LoginProvider; username?: string }>({
      query: ({ provider, username }) => ({ url: `account/${provider}/complete`, method: 'POST', body: { username } }),
    }),
  }),
})
