import { createContext, useContext, useSyncExternalStore } from 'react'
import { resolveDeckTheme } from './deckThemes'
import type { DeckTheme } from './deckThemes'

const storageKey = 'joelitaire.deck-theme'
const changed = 'joelitaire:deck-theme'
let sessionTheme: DeckTheme | undefined
export const SupporterPackAccess = createContext(false)

export function useSupporterPackAccess() {
  return useContext(SupporterPackAccess)
}

function currentTheme() {
  try {
    return sessionTheme ?? resolveDeckTheme(window.localStorage.getItem(storageKey))
  } catch {
    return sessionTheme ?? resolveDeckTheme(null)
  }
}

function subscribe(onChange: () => void) {
  window.addEventListener(changed, onChange)
  window.addEventListener('storage', onChange)
  return () => {
    window.removeEventListener(changed, onChange)
    window.removeEventListener('storage', onChange)
  }
}

export function useDeckTheme() {
  const theme = useSyncExternalStore(subscribe, currentTheme)
  return useSupporterPackAccess() ? theme : resolveDeckTheme(null)
}

export function selectDeckTheme(id: string) {
  const theme = resolveDeckTheme(id)
  try {
    window.localStorage.setItem(storageKey, theme.id)
    sessionTheme = undefined
  } catch {
    sessionTheme = theme
  }
  window.dispatchEvent(new Event(changed))
}
