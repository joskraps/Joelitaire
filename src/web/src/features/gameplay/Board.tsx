import { useId, useLayoutEffect, useRef, useState } from 'react'
import type { CSSProperties } from 'react'
import { deckImage } from './deck-themes/deckThemes'
import type { IllustratedDeck } from './deck-themes/deckThemes'
import { IllustratedCardFace } from './deck-themes/IllustratedCardFace'
import { useDeckTheme } from './deck-themes/useDeckTheme'
import { useCardDrag } from './useCardDrag'
import type { Action, Card, BoardState, Pile, Suit } from './boardTypes'

const suits = ['clubs', 'diamonds', 'hearts', 'spades'] as const
const symbols: Record<Suit, string> = { clubs: '♣', diamonds: '♦', hearts: '♥', spades: '♠' }
const ranks = ['','A','2','3','4','5','6','7','8','9','10','J','Q','K']
type Selection = { from: Pile; count: number }

function samePile(first: Pile, second: Pile) {
  return first.pile === second.pile && first.index === second.index
}

function isRed(card: Card) {
  return card.suit === 'hearts' || card.suit === 'diamonds'
}

function isLegalDrop(game: BoardState, from: Pile, to: Pile, count: number) {
  if (samePile(from, to) || to.pile === 'waste') return false
  const stack = from.pile === 'tableau' ? game.tableau[from.index].slice(-count) : [
    from.pile === 'foundation' ? game.foundations[from.index] : game.wasteTop,
  ]
  const first = stack[0]
  if (!first || stack.length !== count) return false
  if (to.pile === 'foundation')
    return count === 1 && suits[to.index] === first.suit && first.rank === (game.foundations[to.index]?.rank ?? 0) + 1

  for (let index = 1; index < stack.length; index++) {
    const lower = stack[index - 1]
    const upper = stack[index]
    if (!lower || !upper || lower.rank !== upper.rank + 1 || isRed(lower) === isRed(upper)) return false
  }

  const destination = game.tableau[to.index]
  const top = destination.at(-1)
  return destination.length === 0 ? first.rank === 13
    : !!top && top.rank === first.rank + 1 && isRed(top) !== isRed(first)
}

function CardFace({ card, deck }: { card: Card; deck?: IllustratedDeck }) {
  const index = <><span className="rank">{ranks[card.rank]}</span><span className="suit">{symbols[card.suit]}</span></>
  if (deck) return <IllustratedCardFace card={card} deck={deck} red={isRed(card)} symbol={symbols[card.suit]} index={index} />
  return (
    <span className={`face ${isRed(card) ? 'red' : ''}`} aria-hidden="true">
      {index}
    </span>
  )
}

function cardName(card: Card) {
  return `${ranks[card.rank]} of ${card.suit}`
}

export function Board({ game, version, disabled, onAction, allowRecycle = true, manualFlip = false }: {
  game: BoardState; version?: number; disabled: boolean; onAction: (action: Action) => void; allowRecycle?: boolean; manualFlip?: boolean
}) {
  const deck = useDeckTheme()
  const illustratedDeck = 'paper' in deck ? deck : undefined
  const faceStyle = illustratedDeck ? {
    backgroundColor: illustratedDeck.paper,
    '--deck-edge': illustratedDeck.ink,
  } satisfies CSSProperties & { '--deck-edge': string } : undefined
  const backStyle = illustratedDeck ? { ...faceStyle, backgroundImage: `url("${deckImage(illustratedDeck, 'back')}")` } : undefined
  const [selection, setSelection] = useState<{ value: Selection | null; version?: number }>()
  const selected = selection?.version === version ? selection?.value ?? null : null
  const select = (value: Selection | null) => setSelection({ value, version })
  const stockCountId = useId()
  const wasteCountId = useId()
  const destinationHintId = useId()
  const board = useRef<HTMLDivElement>(null)
  const stock = useRef<HTMLButtonElement>(null)
  const restoreFocus = useRef(false)

  useLayoutEffect(() => {
    if (disabled || !restoreFocus.current || !board.current) return
    restoreFocus.current = false
    const document = board.current.ownerDocument
    if (document.activeElement !== document.body && !board.current.contains(document.activeElement)) return
    const target = stock.current?.disabled ? board.current.querySelector<HTMLButtonElement>('button:enabled') : stock.current
    const focusTarget = target ?? board.current
    focusTarget.focus()
  }, [disabled, version])

  function submit(action: Action, keyboard: boolean) {
    restoreFocus.current = keyboard
    onAction(action)
  }
  const drag = useCardDrag(disabled, onAction, () => select(null), (from, to, count) => isLegalDrop(game, from, to, count))

  function clickPile(pile: Pile, count: number, canReceiveSelection: boolean, keyboard: boolean) {
    if (selected && !samePile(selected.from, pile) && pile.pile !== 'waste' && canReceiveSelection) {
      submit({ action: 'move', from: selected.from, to: pile, count: selected.count }, keyboard)
      return
    }
    select(count === 0 || (selected && samePile(selected.from, pile) && selected.count === count)
      ? null : { from: pile, count })
  }

  function cardButton(pile: Pile, card: Card | null, count: number, label: string, empty?: string) {
    const picked = !!selected && samePile(selected.from, pile) && selected.count === count
    const legalTarget = !disabled && !!selected && count <= 1 && isLegalDrop(game, selected.from, pile, selected.count)
    const canTarget = !!selected && !samePile(selected.from, pile) && pile.pile !== 'waste'
    const isFoundationSource = card !== null && count === 1 && pile.pile !== 'foundation'
    const foundationIndex = isFoundationSource ? suits.indexOf(card.suit) : -1
    const nextFoundationRank = (game.foundations[foundationIndex]?.rank ?? 0) + 1
    const canAdvanceFoundation = isFoundationSource && card.rank === nextFoundationRank
    // A foundation-ready tableau card can also be clicked to start a new move.
    // Only use it as a destination when the selected card can stack on it.
    const sourceColumn = selected?.from.pile === 'tableau' ? game.tableau[selected.from.index!] : undefined
    const selectedCard = sourceColumn ? sourceColumn.at(-selected!.count)
      : selected?.from.pile === 'waste' ? game.wasteTop
      : selected?.from.pile === 'foundation' ? game.foundations[selected.from.index!] : null
    const canReceiveSelection = !canAdvanceFoundation || (!!selectedCard &&
      selectedCard.rank === card.rank - 1 && isRed(selectedCard) !== isRed(card))
    return (
      <button className={`card ${card ? '' : 'slot'}`}
        style={card ? faceStyle : undefined}
        disabled={disabled || (!card && !canTarget)}
        aria-label={label}
        aria-pressed={picked}
        aria-describedby={legalTarget ? destinationHintId : undefined}
        data-legal-target={legalTarget ? '' : undefined}
        data-movable={card && !disabled ? '' : undefined}
        onPointerDown={card ? (event) => drag.pointerDown(event, pile, count) : undefined}
        onPointerMove={drag.pointerMove}
        onPointerUp={drag.pointerUp}
        onPointerCancel={drag.cancel}
        onLostPointerCapture={drag.cancel}
        onClick={(event) => {
          if (!drag.consumesClick(event)) clickPile(pile, count, canReceiveSelection, event.detail === 0)
        }}
        onDoubleClick={!disabled && canAdvanceFoundation ? () => {
          select(null)
          onAction({ action: 'move', from: pile, to: { pile: 'foundation', index: foundationIndex }, count: 1 })
        } : undefined}>
        {card ? <CardFace card={card} deck={illustratedDeck} /> : <span aria-hidden="true">{empty}</span>}
      </button>
    )
  }

  return (
    <div className="board-scroll">
      <div ref={board} className="board" tabIndex={-1} role="group" aria-label="Klondike board">
        <span id={destinationHintId} hidden>Legal destination</span>
        <div className="board-piles">
          <div className="board-stock-row">
            <div className="pile stock-pile">
              <span id={stockCountId} hidden>{game.stockCount} in stock</span>
              <button ref={stock} className={`card ${game.stockCount ? 'back' : 'slot'}`}
                style={game.stockCount ? backStyle : undefined}
                aria-label={game.stockCount ? 'Draw from stock' : allowRecycle ? 'Recycle waste' : 'Stock empty'}
                aria-describedby={stockCountId}
                disabled={disabled || (!game.stockCount && (!game.wasteCount || !allowRecycle))}
                onClick={(event) => submit({ action: game.stockCount ? 'draw' : 'recycle' }, event.detail === 0)}>
                <span aria-hidden="true">{game.stockCount ? 'Draw' : allowRecycle ? '↻' : '—'}</span>
              </button>
            </div>
            <div className="pile waste-pile">
              <span id={wasteCountId} hidden>{game.wasteCount} in waste</span>
              <div className="waste-stack" role="group" aria-label="Waste cards" aria-describedby={wasteCountId}>
                {game.drawCount === 3 && game.wasteCards.slice(0, -1).map((card) => (
                  <div className="card" style={faceStyle} role="img" aria-label={`${cardName(card)}, covered waste`} key={cardName(card)}>
                    <CardFace card={card} deck={illustratedDeck} />
                  </div>
                ))}
                {cardButton({ pile: 'waste' }, game.wasteTop, 1, game.wasteTop ? `${cardName(game.wasteTop)}, waste` : 'Empty waste')}
              </div>
            </div>
          </div>
          <div className="board-spacer" aria-hidden="true" />
          {game.foundations.map((card, index) => (
            <div className="pile" key={suits[index]}
              data-drop-pile="foundation" data-drop-index={index}>
              {cardButton({ pile: 'foundation', index }, card, card ? 1 : 0,
                `${suits[index]} foundation${card ? `, ${cardName(card)}` : ', empty'}`, symbols[suits[index]])}
              <span className="pile-label">{suits[index]}</span>
            </div>
          ))}
        </div>

        <div className="board-tableau">
          {game.tableau.map((cards, column) => (
            <section className="column" key={column} aria-label={`Column ${column + 1}`}
              data-drop-pile="tableau" data-drop-index={column}>
              {cards.length === 0 && cardButton({ pile: 'tableau', index: column }, null, 0, `Empty column ${column + 1}`)}
              {cards.map((card, index) => {
                const top = index === cards.length - 1
                return (
                  <div className={top ? 'last' : card ? 'overlap' : 'overlap covered'} key={card ? cardName(card) : `hidden-${index}`}>
                    {card
                      ? cardButton({ pile: 'tableau', index: column }, card, cards.length - index, `${cardName(card)}, column ${column + 1}`)
                      : manualFlip && top
                        ? <button className="card back" style={backStyle} disabled={disabled} aria-label={`Flip card in column ${column + 1}`}
                          onClick={event => submit({ action: 'flip', from: { pile: 'tableau', index: column } }, event.detail === 0)}><span>Flip</span></button>
                        : <div className="card back" style={backStyle} aria-label="Face-down card" role="img" />}
                  </div>
                )
              })}
            </section>
          ))}
        </div>
      </div>
    </div>
  )
}
