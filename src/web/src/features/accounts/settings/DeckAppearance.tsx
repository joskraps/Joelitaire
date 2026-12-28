import { useId, useState } from 'react'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { DropdownMenu, DropdownMenuContent, DropdownMenuRadioGroup, DropdownMenuRadioItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu'
import { deckImage, deckThemes, resolveDeckTheme } from '../../gameplay/deck-themes/deckThemes'
import { selectDeckTheme, useDeckTheme, useSupporterPackAccess } from '../../gameplay/deck-themes/useDeckTheme'

export function DeckAppearance() {
  const deck = useDeckTheme()
  const hasPack = useSupporterPackAccess()
  const labelId = useId()
  const valueId = useId()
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
      <h2 id="appearance-heading" tabIndex={-1}>Appearance</h2>
      <Card className="account-card deck-settings">
        <div className="deck-settings-label">
          <span id={labelId}>Deck theme</span>
          <DropdownMenu>
            <DropdownMenuTrigger asChild>
              <Button className="deck-picker-trigger" aria-labelledby={`${labelId} ${valueId}`}>
                <span id={valueId}>{preview.name}</span><span aria-hidden="true">▾</span>
              </Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align="start" collisionPadding={8} className="deck-picker-menu" aria-labelledby={labelId}>
              <DropdownMenuRadioGroup value={preview.id} onValueChange={chooseDeck}>
                {deckThemes.map(option => (
                  <DropdownMenuRadioItem key={option.id} value={option.id} className="deck-picker-option" textValue={option.name}>
                    {'paper' in option
                      ? <img className="deck-picker-thumbnail" src={deckImage(option, 'preview')} alt="" loading="lazy" />
                      : <span className="deck-picker-thumbnail deck-picker-classic" aria-hidden="true">A♠</span>}
                    <span>{option.name}{!hasPack && option.id !== 'classic' && <small>Supporter pack</small>}</span>
                    {preview.id === option.id && <span aria-hidden="true">✓</span>}
                  </DropdownMenuRadioItem>
                ))}
              </DropdownMenuRadioGroup>
            </DropdownMenuContent>
          </DropdownMenu>
        </div>
        <p className="account-card-copy">Your choice is saved in this browser.</p>
        {locked && <p role="status">This deck requires the supporter pack. Classic is active.</p>}
        {'paper' in preview && <img className="deck-preview" src={deckImage(preview, 'preview')}
          alt={`${preview.name} deck concept with a card back and sample faces`} />}
      </Card>
    </section>
  )
}
