import { useSyncExternalStore } from 'react'
import { resolveDeckTheme } from './deckThemes'
import type { DeckTheme } from './deckThemes'

const storageKey = 'joelitaire.deck-theme'
const changed = 'joelitaire:deck-theme'
let sessionTheme: DeckTheme | undefined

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
  return useSyncExternalStore(subscribe, currentTheme)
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
