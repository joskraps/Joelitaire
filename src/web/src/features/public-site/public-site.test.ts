import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { legacyGameDestination } from './legacyGameDestination'

describe('public site', () => {
  it.each([
    ['../../../index.html', 'Play Klondike Solitaire', '/how-to-play/'],
    ['../../../how-to-play/index.html', 'How to play Klondike Solitaire', '/'],
  ])('includes public content and navigation in %s', (file, heading, publicLink) => {
    const html = readFileSync(new URL(file, import.meta.url), 'utf8')
    const document = new DOMParser().parseFromString(html, 'text/html')

    expect(document.querySelector('main h1')?.textContent).toBe(heading)
    expect(document.querySelector('meta[name="description"]')?.getAttribute('content')).toBeTruthy()
    expect(document.querySelector(`a[href="${publicLink}"]`)).not.toBeNull()
    expect(document.querySelector('main a[href="/play/"]')?.textContent).toBe('Play Solitaire')
  })

  it('leaves the public homepage open when there is no game fragment', () => {
    expect(legacyGameDestination({ search: '?campaign=example', hash: '' })).toBeUndefined()
  })

  it.each(['#home', '#/coop/example?invite=abc', '#reset-password?token=a%2Bb', '#google/complete'])(
    'preserves the query and game fragment for %s', hash => {
      expect(legacyGameDestination({ search: '?source=test', hash })).toBe('/play/?source=test' + hash)
    },
  )
})
