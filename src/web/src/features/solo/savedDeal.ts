function storageKey(accountId: string) {
  return `joelitaire.solo.game.${accountId}`
}

export function readSavedDeal(accountId: string) {
  try { return sessionStorage.getItem(storageKey(accountId)) ?? '' } catch { return '' }
}

export function saveDeal(accountId: string, gameId: string) {
  try { sessionStorage.setItem(storageKey(accountId), gameId) } catch { /* The deal stays open in this tab. */ }
}

export function clearSavedDeal(accountId: string) {
  try { sessionStorage.removeItem(storageKey(accountId)) } catch { /* Storage may be unavailable. */ }
}
