import { api } from '../../../app/api'
import type { Account } from '../session/sessionApi'

type Credentials = { username: string; password: string; email?: string }

export const { useAuthenticateMutation } = api.injectEndpoints({
  endpoints: (builder) => ({
    authenticate: builder.mutation<Account, { mode: 'login' | 'register'; credentials: Credentials }>({
      query: ({ mode, credentials }) => ({ url: `account/${mode}`, method: 'POST', body: credentials }),
    }),
  }),
})
