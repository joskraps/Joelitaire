import { api } from '../../../app/api'

export type Account = { id: string; username: string; displayName?: string | null; hasPassword?: boolean; googleLinked?: boolean; amazonLinked?: boolean; appleLinked?: boolean; email?: string | null; emailConfirmed?: boolean; confirmationRequired?: boolean; supporterPack?: boolean }

export const sessionApi = api.injectEndpoints({
  endpoints: (builder) => ({
    getSession: builder.query<Account | null, void>({
      async queryFn(_arg, _context, _options, request) {
        const result = await request('account/session')
        if (result.error?.status === 401) return { data: null }
        if (result.error) return { error: result.error }
        return { data: result.data as Account }
      },
      providesTags: ['Session'],
    }),
    signOut: builder.mutation<void, void>({
      query: () => ({ url: 'account/logout', method: 'POST' }),
    }),
  }),
})

export const { useGetSessionQuery, useSignOutMutation } = sessionApi
