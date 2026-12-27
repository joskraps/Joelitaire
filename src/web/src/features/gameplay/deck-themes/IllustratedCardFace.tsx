import type { ReactNode } from 'react'
import type { Card, Suit } from '../boardTypes'
import { deckImage } from './deckThemes'
import type { IllustratedDeck } from './deckThemes'

type Point = readonly [number, number]

const middle: Point = [50, 50]
const corners: Point[] = [[25, 16], [75, 16], [25, 84], [75, 84]]
const six: Point[] = [...corners, [25, 50], [75, 50]]
const eight: Point[] = [...corners, [25, 39], [75, 39], [25, 61], [75, 61]]

const layouts: Record<number, Point[]> = {
  1: [middle],
  2: [[50, 18], [50, 82]],
  3: [[50, 18], middle, [50, 82]],
  4: corners,
  5: [...corners, middle],
  6: six,
  7: [...six, [50, 30]],
  8: [...six, [50, 30], [50, 70]],
  9: [...eight, middle],
  10: [...eight, [50, 24], [50, 76]],
}

const spriteColumns: Record<Suit, number> = { clubs: 0, diamonds: 1, hearts: 2, spades: 3 }

export function IllustratedCardFace({ card, deck, red, symbol, index }: {
  card: Card
  deck: IllustratedDeck
  red: boolean
  symbol: string
  index: ReactNode
}) {
  const row = card.rank >= 11 ? card.rank - 11 : card.rank === 1 && card.suit === 'spades' ? 3 : undefined
  const src = deckImage(deck, 'faces')
  const pips = layouts[card.rank] ?? [middle]

  return (
    <span className="face illustrated-face" style={{ color: red ? deck.red : deck.ink }} aria-hidden="true">
      <span className="face-index">{index}</span>
      <span className="face-field">
        {pips.map(([x, y]) => (
          <span key={`${x}-${y}`} className="face-pip" data-large={pips.length === 1 || undefined}
            data-inverted={y > 50 || undefined} style={{ left: `${x}%`, top: `${y}%` }}>{symbol}</span>
        ))}
        {row !== undefined && (
          <span className="face-art-window">
            <span className="face-art-cell">
              <img key={src} className="face-illustration" src={src} alt="" draggable={false}
                style={{ left: `${-100 * spriteColumns[card.suit]}%`, top: `${-100 * row}%` }}
                onLoad={event => { event.currentTarget.dataset.ready = '' }}
                onError={event => { event.currentTarget.hidden = true }} />
            </span>
          </span>
        )}
      </span>
      <span className="face-index face-index-bottom">{index}</span>
    </span>
  )
}
