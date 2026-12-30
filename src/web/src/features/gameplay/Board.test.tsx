import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, expect, test, vi } from 'vitest'
import { Board } from './Board'
import { initialBoard } from './board.fixture'
import { deckThemes } from './deck-themes/deckThemes'
import { SupporterPackAccess } from './deck-themes/useDeckTheme'
import type { Action, BoardState, Suit } from './boardTypes'

afterEach(cleanup)

function relativeLuminance(color: string) {
  expect(color).toMatch(/^#[a-f\d]{6}$/i)
  const channels = [1, 3, 5].map(offset => Number.parseInt(color.slice(offset, offset + 2), 16) / 255)
  const [red, green, blue] = channels.map(value => value <= .04045 ? value / 12.92 : ((value + .055) / 1.055) ** 2.4)
  return .2126 * red + .7152 * green + .0722 * blue
}

test('every illustrated deck provides readable rank and suit colors on its face background', () => {
  const illustrated = deckThemes.filter(deck => 'paper' in deck)
  expect(illustrated.length).toBeGreaterThan(0)
  for (const deck of illustrated) {
    const background = relativeLuminance(deck.paper)
    for (const suitColor of [deck.ink, deck.red]) {
      const ink = relativeLuminance(suitColor)
      const ratio = (Math.max(background, ink) + .05) / (Math.min(background, ink) + .05)
      expect(ratio, `${deck.name} suit contrast for ${suitColor}`).toBeGreaterThanOrEqual(4.5)
    }
  }
})

function renderBoard(game: BoardState = initialBoard, disabled = false) {
  const onAction = vi.fn<(action: Action) => void>()
  render(<Board game={game} disabled={disabled} onAction={onAction} />)
  return onAction
}

test('exposes pile counts as descriptions without visible stock and waste labels', () => {
  renderBoard()
  expect(screen.getByRole('button', { name: 'Draw from stock', description: '24 in stock' })).toBeTruthy()
  expect(screen.getByRole('group', { name: 'Waste cards', description: '0 in waste' })).toBeTruthy()
  expect(screen.queryByText(/^Stock ·|^Waste ·/)).toBeNull()
})

test('uses the saved theme for stock, hidden cards, and visible face artwork', () => {
  const key = 'joelitaire.deck-theme'
  window.localStorage.setItem(key, 'signal-city')
  try {
    renderBoard()
    expect(screen.getByRole('button', { name: 'Draw from stock' }).style.backgroundImage).toBe('')
    cleanup()
    render(<SupporterPackAccess value><Board game={initialBoard} disabled={false} onAction={vi.fn()} /></SupporterPackAccess>)
    const stock = screen.getByRole('button', { name: 'Draw from stock' })
    const [hidden] = screen.getAllByRole('img', { name: 'Face-down card' })
    const face = screen.getByRole('button', { name: 'K of clubs, column 1' })
    expect(stock.style.backgroundImage).toContain('/api/account/deck-themes/signal-city/back')
    expect(hidden.style.backgroundImage).toEqual(stock.style.backgroundImage)
    expect(stock.style.getPropertyValue('--deck-edge')).toBe('#54e6ff')
    expect(hidden.style.getPropertyValue('--deck-edge')).toBe(stock.style.getPropertyValue('--deck-edge'))
    expect(face.style.getPropertyValue('--deck-edge')).toBe(stock.style.getPropertyValue('--deck-edge'))
    expect(face.querySelector('.face-art-window')?.parentElement).toBe(face.querySelector('.illustrated-face'))
    expect(face.querySelector('img')?.getAttribute('src')).toBe('/api/account/deck-themes/signal-city/faces')
    expect(face.querySelector('.face-index')?.textContent).toBe('K♣')
    expect(face.querySelector('.face-index-bottom')?.textContent).toBe('K♣')
    expect(screen.getByRole('button', { name: 'Q of hearts, column 1' }).querySelector('img')?.getAttribute('src'))
      .toBe('/api/account/deck-themes/signal-city/faces')
    const deuce = screen.getByRole('button', { name: '2 of hearts, column 3' })
    expect(Array.from(deuce.querySelectorAll('.face-pip'), pip => pip.textContent)).toEqual(['♥', '♥'])
    expect(deuce.querySelector('img')).toBeNull()
    const image = face.querySelector('img')!
    fireEvent.load(image)
    expect(image.hasAttribute('data-ready')).toBe(true)
    fireEvent.error(image)
    expect(image.hidden).toBe(true)
  } finally {
    window.localStorage.removeItem(key)
  }
})

test('moves the entire overlapped stack preview with the pointer and drops it once', () => {
  const onAction = renderBoard()
  const stack = screen.getByRole('button', { name: 'K of clubs, column 1' })
  const follower = screen.getByRole('button', { name: 'Q of hearts, column 1' })
  stack.getBoundingClientRect = () => new DOMRect(0, 0, 60, 84)
  follower.getBoundingClientRect = () => new DOMRect(0, 26, 60, 84)
  const destination = screen.getByRole('region', { name: 'Column 4' })
  const originalHitTest = document.elementFromPoint
  document.elementFromPoint = vi.fn(() => destination)
  try {
    fireEvent.pointerDown(stack, { pointerId: 1, button: 0, clientX: 10, clientY: 20 })
    fireEvent.pointerMove(stack, { pointerId: 1, clientX: 12, clientY: 22 })
    expect(document.querySelector('.drag-card-preview')).toBeNull()
    fireEvent.pointerMove(stack, { pointerId: 1, clientX: 40, clientY: 60 })
    expect(destination.hasAttribute('data-legal-drop')).toBe(true)
    const preview = document.querySelector<HTMLElement>('.drag-card-preview')
    expect(Array.from(preview?.children ?? []).map((card) => card.textContent)).toEqual(['K♣', 'Q♥'])
    expect((preview?.children[1] as HTMLElement).style.transform).toBe('translate(0px, 26px)')
    expect(preview?.style.transform).toBe('translate3d(22px, 32px, 0)')
    expect(stack.hasAttribute('data-drag-source')).toBe(true)
    expect(follower.hasAttribute('data-drag-source')).toBe(true)
    fireEvent.pointerMove(stack, { pointerId: 1, clientX: 80, clientY: 100 })
    expect(preview?.style.transform).toBe('translate3d(62px, 72px, 0)')
    expect(onAction).not.toHaveBeenCalled()
    fireEvent.pointerUp(stack, { pointerId: 1, clientX: 80, clientY: 100 })
    fireEvent.click(stack, { detail: 1 })
    expect(document.querySelector('.drag-card-preview')).toBeNull()
    expect(destination.hasAttribute('data-legal-drop')).toBe(false)
    expect(stack.hasAttribute('data-drag-source')).toBe(false)
    expect(follower.hasAttribute('data-drag-source')).toBe(false)
    expect(stack.getAttribute('aria-pressed')).toBe('false')
    expect(onAction).toHaveBeenCalledExactlyOnceWith({
      action: 'move', from: { pile: 'tableau', index: 0 }, to: { pile: 'tableau', index: 3 }, count: 2,
    })
  } finally {
    document.elementFromPoint = originalHitTest
  }
})

test('uses every court rank and suit independently and draws the correct pip counts', () => {
  const suits: Suit[] = ['clubs', 'diamonds', 'hearts', 'spades']
  const game = {
    ...initialBoard,
    tableau: [
      ...suits.map(suit => Array.from({ length: 13 }, (_, index) => ({ rank: index + 1, suit }))),
      [], [], [],
    ],
  }
  const key = 'joelitaire.deck-theme'
  window.localStorage.setItem(key, 'dust-meridian')
  try {
    render(<SupporterPackAccess value><Board game={game} disabled={false} onAction={vi.fn()} /></SupporterPackAccess>)
    suits.forEach((suit, column) => {
      const address = `column ${column + 1}`
      for (let rank = 2; rank <= 10; rank++) {
        const card = screen.getByRole('button', { name: `${rank} of ${suit}, ${address}` })
        expect(card.querySelectorAll('.face-pip')).toHaveLength(rank)
        expect(card.querySelector('img')).toBeNull()
      }
      for (const [row, symbol] of ['J', 'Q', 'K'].entries()) {
        const card = screen.getByRole('button', { name: `${symbol} of ${suit}, ${address}` })
        const sprite = card.querySelector('img')
        expect(sprite?.getAttribute('src')).toBe('/api/account/deck-themes/dust-meridian/faces')
        expect(sprite?.style.left).toBe(`${column * -100}%`)
        expect(sprite?.style.top).toBe(`${row * -100}%`)
      }
      const ace = screen.getByRole('button', { name: `A of ${suit}, ${address}` })
      expect(ace.querySelectorAll('.face-pip')).toHaveLength(1)
      expect(ace.querySelector('img')?.getAttribute('src'))
        .toBe(suit === 'spades' ? '/api/account/deck-themes/dust-meridian/faces' : undefined)
      if (suit === 'spades') {
        expect(ace.querySelector('img')?.style.left).toBe('-300%')
        expect(ace.querySelector('img')?.style.top).toBe('-300%')
      }
    })
  } finally {
    window.localStorage.removeItem(key)
  }
})

test('restores the card when its drag is canceled', () => {
  const onAction = renderBoard()
  const card = screen.getByRole('button', { name: 'A of diamonds, column 2' })
  fireEvent.pointerDown(card, { pointerId: 1, button: 0, clientX: 10, clientY: 20 })
  fireEvent.pointerMove(card, { pointerId: 1, clientX: 40, clientY: 50 })
  expect(document.querySelector('.drag-card-preview')).toBeTruthy()
  fireEvent.pointerCancel(card, { pointerId: 1 })
  expect(document.querySelector('.drag-card-preview')).toBeNull()
  expect(card.hasAttribute('data-drag-source')).toBe(false)
  expect(onAction).not.toHaveBeenCalled()
})

test('highlights only legal destinations and clears the hints on a new board version', async () => {
  const onAction = vi.fn<(action: Action) => void>()
  const user = userEvent.setup()
  const view = render(<Board game={initialBoard} version={0} disabled={false} onAction={onAction} />)

  await user.click(screen.getByRole('button', { name: 'A of diamonds, column 2' }))
  const legal = screen.getByRole('button', { name: 'diamonds foundation, empty', description: 'Legal destination' })
  expect(legal.hasAttribute('data-legal-target')).toBe(true)
  expect(screen.queryByRole('button', { name: 'clubs foundation, empty', description: 'Legal destination' })).toBeNull()
  expect(screen.queryByRole('button', { name: 'Empty column 4', description: 'Legal destination' })).toBeNull()
  expect(onAction).not.toHaveBeenCalled()

  view.rerender(<Board game={initialBoard} version={1} disabled={false} onAction={onAction} />)
  expect(document.querySelector('[data-legal-target]')).toBeNull()
})

test('selects a card and destination with the keyboard', async () => {
  const onAction = renderBoard()
  const user = userEvent.setup()
  screen.getByRole('button', { name: 'A of diamonds, column 2' }).focus()
  await user.keyboard('{Enter}')
  screen.getByRole('button', { name: 'diamonds foundation, empty' }).focus()
  await user.keyboard('{Enter}')
  expect(onAction).toHaveBeenCalledExactlyOnceWith({
    action: 'move', from: { pile: 'tableau', index: 1 }, to: { pile: 'foundation', index: 1 }, count: 1,
  })
})

test('double-clicks an ace onto an empty suit foundation', async () => {
  const onAction = renderBoard()
  await userEvent.setup().dblClick(screen.getByRole('button', { name: 'A of diamonds, column 2' }))
  expect(onAction).toHaveBeenCalledExactlyOnceWith({
    action: 'move', from: { pile: 'tableau', index: 1 }, to: { pile: 'foundation', index: 1 }, count: 1,
  })
})

test('double-clicks the next rank from waste onto its suit foundation', async () => {
  const onAction = renderBoard({
    ...initialBoard,
    wasteCount: 1,
    wasteTop: { rank: 2, suit: 'diamonds' },
    foundations: [null, { rank: 1, suit: 'diamonds' }, null, null],
  })
  await userEvent.setup().dblClick(screen.getByRole('button', { name: '2 of diamonds, waste' }))
  expect(onAction).toHaveBeenCalledExactlyOnceWith({
    action: 'move', from: { pile: 'waste' }, to: { pile: 'foundation', index: 1 }, count: 1,
  })
})

test('leaves ineligible cards and a covered card alone', async () => {
  const onAction = renderBoard({
    ...initialBoard,
    tableau: [[{ rank: 2, suit: 'diamonds' }, { rank: 1, suit: 'clubs' }], ...initialBoard.tableau.slice(1)],
    foundations: [null, { rank: 1, suit: 'diamonds' }, null, null],
  })
  const user = userEvent.setup()
  await user.dblClick(screen.getByRole('button', { name: '2 of hearts, column 3' }))
  await user.dblClick(screen.getByRole('button', { name: '2 of diamonds, column 1' }))
  expect(onAction).not.toHaveBeenCalled()
})

test('recycles the waste after the stock is exhausted', async () => {
  const onAction = renderBoard({ ...initialBoard, stockCount: 0, wasteCount: 24 })
  await userEvent.setup().click(screen.getByRole('button', { name: 'Recycle waste' }))
  expect(onAction).toHaveBeenCalledExactlyOnceWith({ action: 'recycle' })
})

test('shows the recent Draw Three waste but lets the player select only its top card', async () => {
  const card = { rank: 1, suit: 'diamonds' } as const
  const onAction = renderBoard({
    ...initialBoard,
    drawCount: 3,
    wasteCount: 3,
    wasteCards: [{ rank: 8, suit: 'clubs' }, { rank: 7, suit: 'hearts' }, card],
    wasteTop: card,
  })
  const waste = screen.getByRole('group', { name: 'Waste cards' })
  const cards = within(waste).getAllByRole('img')
  expect(cards.map((card) => card.getAttribute('aria-label'))).toEqual([
    '8 of clubs, covered waste', '7 of hearts, covered waste',
  ])
  expect(within(waste).getAllByRole('button')).toHaveLength(1)
  await userEvent.setup().dblClick(screen.getByRole('button', { name: 'A of diamonds, waste' }))
  expect(onAction).toHaveBeenCalledExactlyOnceWith({
    action: 'move', from: { pile: 'waste' }, to: { pile: 'foundation', index: 1 }, count: 1,
  })
})

test('double-clicks a foundation-ready tableau card with an unrelated card selected', async () => {
  const onAction = renderBoard({
    ...initialBoard,
    foundations: [null, null, { rank: 1, suit: 'hearts' }, null],
  })
  const user = userEvent.setup()
  await user.click(screen.getByRole('button', { name: 'Q of hearts, column 1' }))
  const two = screen.getByRole('button', { name: '2 of hearts, column 3' })
  await user.dblClick(two)
  expect(onAction).toHaveBeenCalledExactlyOnceWith({
    action: 'move', from: { pile: 'tableau', index: 2 }, to: { pile: 'foundation', index: 2 }, count: 1,
  })
  expect(two.getAttribute('aria-pressed')).toBe('false')
})

test('keeps click-to-place onto a foundation-ready tableau card when the selected card fits', async () => {
  const onAction = renderBoard({
    ...initialBoard,
    wasteTop: { rank: 1, suit: 'clubs' },
    wasteCount: 1,
    foundations: [null, null, { rank: 1, suit: 'hearts' }, null],
  })
  const user = userEvent.setup()
  await user.click(screen.getByRole('button', { name: 'A of clubs, waste' }))
  await user.click(screen.getByRole('button', { name: '2 of hearts, column 3' }))
  expect(onAction).toHaveBeenCalledExactlyOnceWith({
    action: 'move', from: { pile: 'waste' }, to: { pile: 'tableau', index: 2 }, count: 1,
  })
})

test('highlights only legal destinations under the pointer and clears the hint on cancel', () => {
  const onAction = renderBoard()
  const ace = screen.getByRole('button', { name: 'A of diamonds, column 2' })
  const legal = screen.getByRole('button', { name: 'diamonds foundation, empty' }).parentElement!
  const illegal = screen.getByRole('button', { name: 'hearts foundation, empty' }).parentElement!
  const hitTest = document.elementFromPoint
  let hit = legal
  document.elementFromPoint = () => hit
  try {
    fireEvent.pointerDown(ace, { pointerId: 1, button: 0, clientX: 10, clientY: 20 })
    fireEvent.pointerMove(ace, { pointerId: 1, clientX: 40, clientY: 50 })
    expect(legal.hasAttribute('data-legal-drop')).toBe(true)
    hit = illegal
    fireEvent.pointerMove(ace, { pointerId: 1, clientX: 45, clientY: 50 })
    expect(legal.hasAttribute('data-legal-drop')).toBe(false)
    expect(illegal.hasAttribute('data-legal-drop')).toBe(false)
    hit = legal
    fireEvent.pointerMove(ace, { pointerId: 1, clientX: 40, clientY: 50 })
    expect(legal.hasAttribute('data-legal-drop')).toBe(true)
    fireEvent.pointerCancel(ace, { pointerId: 1 })
    expect(legal.hasAttribute('data-legal-drop')).toBe(false)
    expect(onAction).not.toHaveBeenCalled()
  } finally {
    document.elementFromPoint = hitTest
  }
})
