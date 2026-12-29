const pendingDestination = 'joelitaire.sign-in-return'
const playerRoute = /^\/(?:home|profile|friends|achievements|stats|history|solo|challenges|daily|weekly|ranked|race|coop|competition)(?:[/?]|$)/

export function rememberSignInDestination(path: string) {
  try {
    if (playerRoute.test(path)) sessionStorage.setItem(pendingDestination, path)
    else sessionStorage.removeItem(pendingDestination)
  } catch {
    // The sign-in flow also works when storage is unavailable.
  }
}

export function signInDestination() {
  try {
    const path = sessionStorage.getItem(pendingDestination)
    return path && playerRoute.test(path) ? path : '/home'
  } catch {
    return '/home'
  }
}

export function clearSignInDestination() {
  rememberSignInDestination('/')
}
