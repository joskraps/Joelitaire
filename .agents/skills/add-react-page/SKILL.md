---
name: add-react-page
description: Add or change a Joelitaire React screen, feature route or RTK Query integration.
---

# Add a React page

Put components, API definitions and tests under the owning feature in src/web/src/features. Follow PlayerArea and the existing hash route and Home conventions for signed-in screens. Use the server's mode availability for mode entry points.

Inject endpoints into the shared API in src/web/src/app/api.ts. Keep server snapshots and account-scoped caches in RTK Query where appropriate, and use local state for transient interactions. Follow the [realtime rules](../../rules/realtime.md) when a screen receives streamed state. Use the [testing guide](../testing-guide/SKILL.md) to cover observable behavior.

For visual changes, read the [frontend design rules](../../rules/frontend-design.md). Use the existing Tailwind CSS entry point and semantic tokens. Check existing feature controls before adding a shared primitive or bringing in a shadcn dependency.
