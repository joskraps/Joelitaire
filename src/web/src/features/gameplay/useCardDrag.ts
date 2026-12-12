import { useEffect, useRef } from 'react'
import type { MouseEvent, PointerEvent } from 'react'
import type { Action, Pile } from './boardTypes'

const dragThreshold = 5
const shadowPadding = 8

type CardDrag = {
  id: number
  card: HTMLButtonElement
  cards: HTMLButtonElement[]
  from: Pile
  count: number
  startX: number
  startY: number
  offsetX: number
  offsetY: number
  preview?: HTMLDivElement
  highlighted?: HTMLElement
}

function createPreview(drag: CardDrag) {
  const document = drag.card.ownerDocument
  const leadingBounds = drag.card.getBoundingClientRect()
  const preview = document.createElement('div')
  preview.className = 'drag-card-preview'
  preview.setAttribute('aria-hidden', 'true')
  preview.inert = true

  for (const card of drag.cards) {
    const bounds = card.getBoundingClientRect()
    const face = card.cloneNode(true) as HTMLButtonElement
    face.className = 'card'
    face.removeAttribute('aria-pressed')
    face.style.width = `${bounds.width}px`
    face.style.height = `${bounds.height}px`
    face.style.transform = `translate(${bounds.left - leadingBounds.left}px, ${bounds.top - leadingBounds.top}px)`
    preview.append(face)
    card.dataset.dragSource = ''
  }

  document.body.append(preview)
  return preview
}

function clearPreview(drag: CardDrag | null) {
  if (!drag) return
  drag.preview?.remove()
  drag.highlighted?.removeAttribute('data-legal-drop')
  for (const card of drag.cards) delete card.dataset.dragSource
}

function dropTarget(event: PointerEvent<HTMLButtonElement>, source: CardDrag): { element: HTMLElement; pile: Pile } | null {
  const hit = source.card.ownerDocument.elementFromPoint?.(event.clientX, event.clientY)
  const target = hit?.closest<HTMLElement>('[data-drop-pile]')
  if (!target || !source.card.closest('.board')?.contains(target)) return null
  const pile = target.dataset.dropPile
  const index = Number(target.dataset.dropIndex)
  return (pile === 'tableau' || pile === 'foundation') && Number.isInteger(index) ? { element: target, pile: { pile, index } } : null
}

export function useCardDrag(disabled: boolean, onAction: (action: Action) => void, clearSelection: () => void,
  canDrop: (from: Pile, to: Pile, count: number) => boolean) {
  const drag = useRef<CardDrag | null>(null)
  const suppressClick = useRef(false)

  function reset() {
    clearPreview(drag.current)
    drag.current = null
  }

  useEffect(() => {
    if (disabled) reset()
    return reset
  }, [disabled])

  function pointerDown(event: PointerEvent<HTMLButtonElement>, from: Pile, count: number) {
    if (disabled || event.button !== 0 || drag.current) return
    suppressClick.current = false
    const card = event.currentTarget
    const bounds = card.getBoundingClientRect()
    const column = from.pile === 'tableau' ? card.closest('[data-drop-pile="tableau"]') : null
    const columnCards = column?.querySelectorAll<HTMLButtonElement>('button[data-movable]')
    const cards = columnCards ? Array.from(columnCards).slice(-count) : [card]
    drag.current = {
      id: event.pointerId, card, cards, from, count, startX: event.clientX, startY: event.clientY,
      offsetX: event.clientX - bounds.left, offsetY: event.clientY - bounds.top,
    }
    card.setPointerCapture?.(event.pointerId)
  }

  function pointerMove(event: PointerEvent<HTMLButtonElement>) {
    const current = drag.current
    if (!current || current.id !== event.pointerId || disabled) return
    if (!current.preview) {
      const distance = Math.hypot(event.clientX - current.startX, event.clientY - current.startY)
      if (distance < dragThreshold) return
      current.preview = createPreview(current)
      suppressClick.current = true
      clearSelection()
    }
    const x = event.clientX - current.offsetX - shadowPadding
    const y = event.clientY - current.offsetY - shadowPadding
    current.preview.style.transform = `translate3d(${x}px, ${y}px, 0)`
    const target = dropTarget(event, current)
    const highlight = target && canDrop(current.from, target.pile, current.count) ? target.element : undefined
    if (highlight !== current.highlighted) {
      current.highlighted?.removeAttribute('data-legal-drop')
      highlight?.setAttribute('data-legal-drop', '')
      current.highlighted = highlight
    }
  }

  function pointerUp(event: PointerEvent<HTMLButtonElement>) {
    const current = drag.current
    if (!current || current.id !== event.pointerId) return
    const target = !disabled && current.preview ? dropTarget(event, current)?.pile : null
    reset()
    if (target && (target.pile !== current.from.pile || target.index !== current.from.index))
      onAction({ action: 'move', from: current.from, to: target, count: current.count })
  }

  function cancel(event: PointerEvent<HTMLButtonElement>) {
    if (drag.current?.id === event.pointerId) reset()
  }

  function consumesClick(event: MouseEvent<HTMLButtonElement>) {
    if (!suppressClick.current || event.detail === 0) return false
    suppressClick.current = false
    return true
  }

  return { pointerDown, pointerMove, pointerUp, cancel, consumesClick }
}
