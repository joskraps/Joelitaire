import { useLayoutEffect, useState } from 'react'
import { Button } from '@/components/ui/button'

type ColorScheme = 'light' | 'dark'
const storageKey = 'joelitaire.color-scheme'

function savedScheme(): ColorScheme {
  try {
    return window.localStorage.getItem(storageKey) === 'light' ? 'light' : 'dark'
  } catch {
    return 'dark'
  }
}

export function ColorSchemeToggle() {
  const [scheme, setScheme] = useState<ColorScheme>(savedScheme)

  useLayoutEffect(() => {
    const root = document.documentElement
    root.dataset.colorScheme = scheme
    return () => { delete root.dataset.colorScheme }
  }, [scheme])

  function toggle() {
    const next = scheme === 'light' ? 'dark' : 'light'
    try {
      window.localStorage.setItem(storageKey, next)
    } catch {
      // The theme still applies for this session when storage is unavailable.
    }
    setScheme(next)
  }

  return (
    <Button type="button" role="switch" aria-label="Light mode" aria-checked={scheme === 'light'}
      title="Light mode" className="app-appearance-toggle size-11 rounded-full p-0" onClick={toggle}>
      <svg aria-hidden="true" viewBox="0 0 24 24" className="size-5" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round">
        <circle cx="12" cy="12" r="3.75" />
        <path d="M12 2v2m0 16v2M2 12h2m16 0h2M5 5l1.4 1.4m11.2 11.2L19 19M19 5l-1.4 1.4M6.4 17.6 5 19" />
      </svg>
    </Button>
  )
}
