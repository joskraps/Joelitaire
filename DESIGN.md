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

## Interaction states

- **Keyboard focus:** Use an outer amber (`#F9CB72`) ring with a visible offset.
- **Selected card:** Use an inset amber border and expose the selected state with `aria-pressed`. Keep the outer focus ring visible when a selected card also has keyboard focus.

- **Hover:** Slightly lighten the action surface. Outlined actions can gain a subtle fill.
- **Press:** Use a slightly deeper fill. Keep the control size and position steady.
- **Pending:** Show a short status such as Sending move…. Keep the layout stable and disable only controls that could send a conflicting action.

- **Disabled:** Mute the control while keeping its label readable. Show a short reason beside it when the reason helps the player decide what to do next.
- **Feedback:** Use amber and text for recoverable feedback such as a rejected move. Use red and text for errors that block progress, such as a race failing to load. Place the message near the affected control or board.

- **Dragging:** A soft-shadow preview follows the pointer with every card in the moving stack and preserves their overlap. Dim the source cards while dragging. Show a thin amber outline on the legal destination under the pointer. Clear the outline and restore the source cards when the drag is canceled or the drop is rejected.

