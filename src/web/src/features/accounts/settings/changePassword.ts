export async function changePassword(currentPassword: string, newPassword: string) {
  // Keep passwords out of Redux mutation arguments and the session cache.
  const response = await fetch(new URL('/api/account/password', window.location.origin), {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', 'X-Joelitaire-Request': '1' },
    body: JSON.stringify({ currentPassword, newPassword }),
    signal: AbortSignal.timeout(10_000),
  })
  return response.status
}
