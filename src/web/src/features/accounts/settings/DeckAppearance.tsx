import { Card } from '@/components/ui/card'
import { NativeSelect } from '@/components/ui/native-select'
import { deckImage, deckThemes } from '../../gameplay/deck-themes/deckThemes'
import { selectDeckTheme, useDeckTheme } from '../../gameplay/deck-themes/useDeckTheme'

export function DeckAppearance() {
  const deck = useDeckTheme()

  return (
    <section className="account-section" aria-labelledby="appearance-heading">
      <h2 id="appearance-heading">Appearance</h2>
      <Card className="account-card deck-settings">
        <label className="deck-settings-label">
          Deck theme
          <NativeSelect value={deck.id} onChange={event => selectDeckTheme(event.currentTarget.value)}>
            {deckThemes.map(option => <option key={option.id} value={option.id}>{option.name}</option>)}
          </NativeSelect>
        </label>
        <p className="account-card-copy">Your choice is saved in this browser.</p>
        {'paper' in deck && <img className="deck-preview" src={deckImage(deck, 'preview')}
          alt={`${deck.name} deck concept with a card back and sample faces`} />}
      </Card>
    </section>
  )
}
