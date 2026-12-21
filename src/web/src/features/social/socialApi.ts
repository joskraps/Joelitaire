import { api } from '@/app/api'

export type Mode = 'coop' | 'race' | 'competition'
export const modeNames: Record<Mode, string> = {
  coop: 'Private co-op',
  race: 'Player Exhibition',
  competition: 'Shared-board competition',
}
export type Friend = { id: string; username: string; status: 'incoming' | 'outgoing' | 'friend'; online: boolean }
export type Invitation = {
  id: string
  friendId: string
  username: string
  mode: Mode
  status: 'pending' | 'accepted'
  incoming: boolean
  roomId: string | null
  expiresAt: string
  senderSeen: boolean
}
export type Social = { friends: Friend[]; invitations: Invitation[]; availableModes: Mode[] }
type Room = { mode: Mode; roomId: string }

export const { useGetSocialQuery, useLazySearchFriendQuery, useSocialPresenceMutation, useChangeFriendMutation,
  useSendInvitationMutation, useRespondInvitationMutation, useOpenInvitationMutation } = api.injectEndpoints({
  endpoints: builder => ({
    getSocial: builder.query<Social, string>({
      query: () => 'social/', providesTags: ['Social'],
    }),
    searchFriend: builder.query<{ id: string; username: string }, string>({
      query: username => ({ url: 'social/search', params: { username } }),
    }),
    socialPresence: builder.mutation<void, void>({
      query: () => ({ url: 'social/presence', method: 'POST' }),
    }),
    changeFriend: builder.mutation<void, { id: string; action: 'request' | 'accept' | 'remove' }>({
      query: ({ id, action }) => ({
        url: `social/friends/${encodeURIComponent(id)}${action === 'remove' ? '' : '/' + action}`,
        method: action === 'remove' ? 'DELETE' : 'POST',
      }),
      invalidatesTags: ['Social'],
    }),
    sendInvitation: builder.mutation<{ id: string }, { id: string; mode: Mode }>({
      query: ({ id, mode }) => ({ url: `social/friends/${encodeURIComponent(id)}/invite/${mode}`, method: 'POST' }),
      invalidatesTags: ['Social'],
    }),
    respondInvitation: builder.mutation<Room | void, { id: string; accept: boolean }>({
      query: ({ id, accept }) => ({
        url: `social/invitations/${id}${accept ? '/accept' : ''}`, method: accept ? 'POST' : 'DELETE',
      }),
      invalidatesTags: ['Social', 'Profile'],
    }),
    openInvitation: builder.mutation<Room, string>({
      query: id => ({ url: `social/invitations/${id}/open`, method: 'POST' }),
      invalidatesTags: ['Social'],
    }),
  }),
})
