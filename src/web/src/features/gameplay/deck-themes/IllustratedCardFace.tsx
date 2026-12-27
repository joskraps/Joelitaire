import type { ReactNode } from 'react'
import type { Card } from '../boardTypes'
import { deckImage } from './deckThemes'
import type { IllustratedDeck } from './deckThemes'

type Point = readonly [number, number]

const middle: Point = [50, 50]
const corners: Point[] = [[23, 10], [77, 10], [23, 90], [77, 90]]
const six: Point[] = [...corners, [23, 50], [77, 50]]
const eight: Point[] = [...corners, [23, 37], [77, 37], [23, 63], [77, 63]]

const layouts: Record<number, Point[]> = {
  1: [middle],
  2: [[50, 15], [50, 85]],
  3: [[50, 15], middle, [50, 85]],
  4: corners,
  5: [...corners, middle],
  6: six,
  7: [...six, [50, 30]],
  8: [...six, [50, 30], [50, 70]],
  9: [...eight, middle],
  10: [...eight, [50, 24], [50, 76]],
}

const courtRanks: Record<number, string> = { 11: 'jack', 12: 'queen', 13: 'king' }

export function IllustratedCardFace({ card, deck, red, symbol, index }: {
  card: Card
  deck: IllustratedDeck
  red: boolean
  symbol: string
  index: ReactNode
}) {
  const court = courtRanks[card.rank]
  const artwork = court ? `${court}-${card.suit}` : card.rank === 1 && card.suit === 'spades' ? 'ace-spades' : undefined
  const src = artwork && deckImage(deck, artwork)
  const pips = layouts[card.rank] ?? [middle]

  return (
    <span className="face illustrated-face" style={{ color: red ? deck.red : deck.ink }} aria-hidden="true">
      <span className="face-index">{index}</span>
      <span className="face-field">
        {pips.map(([x, y]) => (
          <span key={`${x}-${y}`} className="face-pip" data-large={pips.length === 1 || undefined}
            data-inverted={y > 50 || undefined} style={{ left: `${x}%`, top: `${y}%` }}>{symbol}</span>
        ))}
        {src && <img key={src} className={court ? 'face-illustration court-illustration' : 'face-illustration'}
          src={src} alt="" draggable={false} onError={event => { event.currentTarget.hidden = true }} />}
      </span>
      <span className="face-index face-index-bottom">{index}</span>
    </span>
  )
}
