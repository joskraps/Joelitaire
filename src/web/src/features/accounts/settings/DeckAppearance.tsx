import { useState } from 'react'
import { Card } from '@/components/ui/card'
import { NativeSelect } from '@/components/ui/native-select'
import { deckImage, deckThemes, resolveDeckTheme } from '../../gameplay/deck-themes/deckThemes'
import { selectDeckTheme, useDeckTheme, useSupporterPackAccess } from '../../gameplay/deck-themes/useDeckTheme'

export function DeckAppearance() {
  const deck = useDeckTheme()
  const hasPack = useSupporterPackAccess()
  const [lockedPreviewId, setLockedPreviewId] = useState<string | null>(null)
  const preview = !hasPack && lockedPreviewId ? resolveDeckTheme(lockedPreviewId) : deck
  const locked = !hasPack && preview.id !== 'classic'

  function chooseDeck(id: string) {
    if (!hasPack && id !== 'classic') {
      setLockedPreviewId(id)
      return
    }
    setLockedPreviewId(null)
    selectDeckTheme(id)
  }

  return (
    <section className="account-section" aria-labelledby="appearance-heading">
      <h2 id="appearance-heading">Appearance</h2>
      <Card className="account-card deck-settings">
        <label className="deck-settings-label">
          Deck theme
          <NativeSelect value={preview.id} onChange={event => chooseDeck(event.currentTarget.value)}>
            {deckThemes.map(option => <option key={option.id} value={option.id}>
              {option.name}{!hasPack && option.id !== 'classic' ? ' (Supporter pack)' : ''}
            </option>)}
          </NativeSelect>
        </label>
        <p className="account-card-copy">Your choice is saved in this browser.</p>
        {locked && <p role="status">This deck requires the supporter pack. Classic is active.</p>}
        {'paper' in preview && <img className="deck-preview" src={deckImage(preview, 'preview')}
          alt={`${preview.name} deck concept with a card back and sample faces`} />}
      </Card>
    </section>
  )
}
