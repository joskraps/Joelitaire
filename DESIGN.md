# Joelitaire design system

## Direction

A minimal, modern visual style with a restrained palette and clear hierarchy. Use the playing cards as the visual focus.

## Palette

| Role | Color | Hex | Use |
|---|---|---|---|
| Primary | Deep pine | `#174A3E` | Main actions such as New game, Deal cards, and Start race. |
| Secondary | Warm ivory | `#F5F2E9` | Card faces and light foreground text on dark surfaces. |
| Page background | Near-black charcoal | `#141817` | Main application canvas and playing area. |
| Panel surface | Raised charcoal | `#1C2220` | Panels, settings, and result surfaces. |

Use an outlined treatment for secondary actions.

## Typography

- Use Geist Sans for headings, body text, labels, and controls. Use size and weight to establish hierarchy.
- Use tabular numerals for scores and clocks so live values stay aligned as they change.
- Use Georgia Bold for playing-card ranks.

## Page hierarchy and navigation

- Signed-in non-gameplay pages use one 32px page title (28px on narrow screens), 28px major home section headings, 18px group headings, and 20px card titles. Descriptions use 14px muted text, supporting metadata 12px, and ordinary form labels 14px. Use semantic heading levels in document order. Maintain the compact gameplay header to keep the board in view.
- Use a shared page header with a predictable Home link on secondary pages, a centered title and description on game setup screens, and optional page actions. Indicate the active page in the account navigation. Keep the account menu and Home wordmark accessible at every screen width.
- Use a consistent content width with responsive 16–40px outer padding. Home offers direct in-page navigation to Solo and Multiplayer and groups casual and ranked modes in two columns where space permits and stacks them on narrow screens. Mode cards use the raised surface, a subtle border, rounded corners, 16–20px padding, consistent title/description spacing, and full-width actions in the footer. Cards in the same group have equal heights, with actions anchored at the bottom. Use a subtle amber border accent on ranked cards to distinguish competitive modes.
- Application buttons and input controls have a 44px minimum target height. Primary actions use the pine fill; secondary and resume actions use the outline treatment. Compact gameplay controls retain their dedicated sizes. Stack configuration actions on narrow screens and avoid horizontal overflow at 320 CSS pixels.
- Setup screens place a single configuration card (maximum width 40rem) below the centered header. Keep descriptive copy and the primary action centered, labels and option controls left-aligned, and radio or checkbox choices in padded selectable rows with clear focus and checked states. Room create and join actions use separate aligned panels. Use concise status and retry feedback near the relevant action and reserve room for feedback to limit layout shifts.
- Ranked standings use the same centered card width as game preparation. Center the section title and date or week label between equal-width period buttons. On narrow screens, place the period above the buttons. Use a compact table with muted column headings, right-aligned numeric results, a highlighted signed-in row, and internal horizontal scrolling when necessary. Center the empty state and show page navigation with a page number only when another page is available or the player has browsed beyond page one.
- Display a labeled loading state with a quiet placeholder for asynchronous content, clear empty states and explicit unavailable reasons. Pending actions keep their dimensions and prevent duplicate submissions. Use readable error text and retry actions near the failed request. Respect reduced-motion preferences.

Daily Solo setup shows remaining attempts out of three, the 100% / 85% / 70% completion scoring schedule, and a clear solved or exhausted state with an unranked practice action. Keep the solve attempt in the standings table and show attempt context on the game board and ranked history.

## Interaction states

- **Keyboard focus:** Use an outer amber (`#F9CB72`) ring with a visible offset.
- **Selected card:** Use an inset amber border and expose the selected state with `aria-pressed`. Keep the outer focus ring visible when a selected card also has keyboard focus.

- **Hover:** Slightly lighten the action surface. Outlined actions can gain a subtle fill.
- **Press:** Use a slightly deeper fill. Keep the control size and position steady.
- **Pending:** Show a short status such as Sending move…. Keep the layout stable and disable only controls that could send a conflicting action.

- **Disabled:** Mute the control while keeping its label readable. Show a short reason beside it when the reason helps the player decide what to do next.
- **Feedback:** Use amber and text for recoverable feedback such as a rejected move. Use red and text for errors that block progress, such as a race failing to load. Place the message near the affected control or board.

- **Dragging:** A soft-shadow preview follows the pointer with every card in the moving stack and preserves their overlap. Dim the source cards while dragging. Show a thin amber outline on the legal destination under the pointer. Clear the outline and restore the source cards when the drag is canceled or the drop is rejected.
