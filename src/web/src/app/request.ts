export const requestTimeout = 10_000

export function hasHttpStatus(error: unknown, status: number) {
  return typeof error === 'object' && error !== null && 'status' in error && error.status === status
}

export function prepareRequestHeaders(headers: Headers) {
  headers.set('X-Joelitaire-Request', '1')
  return headers
}

// Credential-bearing requests use the same transport settings without dispatching the body through Redux.
export function postPrivateAccountData(path: string, body: object) {
  return fetch(new URL('/api/account/' + path, window.location.origin), {
    method: 'POST',
    headers: prepareRequestHeaders(new Headers({ 'Content-Type': 'application/json' })),
    body: JSON.stringify(body),
    signal: AbortSignal.timeout(requestTimeout),
  })
}
