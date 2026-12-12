# Frontend design system

Joelitaire uses Tailwind v4 through the Vite plugin. The CSS-first entry point is [src/web/src/styles.css](../../src/web/src/styles.css), imported by [main.tsx](../../src/web/src/main.tsx). Extend the existing CSS entry point when adding utilities or tokens.

## Tokens and component ownership

- Reuse the existing CSS variables and component styles first. When a change needs a shared design value, define it once in the CSS entry point. Give recurring roles semantic names such as surface, foreground, border and focus. Expose semantic variables through Tailwind's `@theme inline` when components need matching utilities.
- Keep gameplay visuals, card layout and interaction states with the owning frontend feature. Share a primitive when multiple features need the same behavior or styling API.
- Keep keyboard operation, visible focus, accessible names, and disabled, pending and error states when adding or replacing interactive elements. For game controls, preserve selection, double-click and drag behavior where the spec requires them.

## shadcn-style primitives

Use the shared primitives in [src/web/src/components/ui](../../src/web/src/components/ui/) for application actions, text and number fields, selects, panels and data tables. The components use shadcn-style composition, with CVA variants for actions, Radix Slot for semantic wrappers, and class merging through [cn](../../src/web/src/lib/cn.ts). The [shadcn configuration](../../src/web/components.json) points at the existing Tailwind entry point and aliases. Keep Joelitaire's semantic tokens when adapting additional components.

Let the owning feature supply content and behavior. Verify native labels, form submission, keyboard access and focus when composing controls. Keep the card board native so its click, pointer capture, drag and double-click handlers stay on the intended elements.

Review new UI against these conventions and use the [testing guide](../skills/testing-guide/SKILL.md) for behavior covered by the spec.
