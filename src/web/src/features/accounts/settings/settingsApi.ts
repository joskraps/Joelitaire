import { api } from '../../../app/api'
import type { Account } from '../session/sessionApi'

export const { useUpdateEmailMutation, useResendEmailConfirmationMutation, useUpdateDisplayNameMutation } = api.injectEndpoints({
  endpoints: (builder) => ({
    updateEmail: builder.mutation<{ account: Account; sent: boolean }, string>({
      query: (email) => ({ url: 'account/email/', method: 'POST', body: { email } }),
    }),
    resendEmailConfirmation: builder.mutation<void, void>({
      query: () => ({ url: 'account/email/resend', method: 'POST', body: {} }),
    }),
    updateDisplayName: builder.mutation<Account, string>({
      query: (displayName) => ({ url: 'account/display-name', method: 'POST', body: { displayName } }),
    }),
  }),
})
