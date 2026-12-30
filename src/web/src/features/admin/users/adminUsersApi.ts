import { api } from '@/app/api'

type UserSummary = { id: string; username: string; emailConfirmed: boolean }
type UserDetail = UserSummary & { email: string | null; providers: string[] }
type UserPage = { users: UserSummary[]; hasNext: boolean }

const adminApi = api.injectEndpoints({
  endpoints: builder => ({
    getAdminAccess: builder.query<{ permissions: string[] }, string>({
      query: () => 'admin/access',
      keepUnusedDataFor: 0,
    }),
    getAdminUsers: builder.query<UserPage, { accountId: string; page: number; search: string }>({
      query: ({ page, search }) => ({ url: 'admin/users/', params: { page, search } }),
      keepUnusedDataFor: 0,
    }),
    getAdminUser: builder.query<UserDetail, { accountId: string; id: string }>({
      query: ({ id }) => 'admin/users/' + encodeURIComponent(id),
      keepUnusedDataFor: 0,
    }),
  }),
})

export const { useGetAdminAccessQuery, useGetAdminUsersQuery, useGetAdminUserQuery } = adminApi
