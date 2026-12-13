import { postPrivateAccountData } from '@/app/request'

export async function changePassword(currentPassword: string, newPassword: string) {
  // Keep passwords out of Redux mutation arguments and the session cache.
  const response = await postPrivateAccountData('password', { currentPassword, newPassword })
  return response.status
}
