---
name: add-full-slice
description: Implement a Joelitaire feature that changes both the API and browser UI, starting from its behavior spec.
---

# Add a full slice

1. Read the affected behavior spec and update it for the requested behavior and acceptance cases.
2. Locate the owning module and frontend feature. Use the [backend feature skill](../add-feature/SKILL.md), [architecture rules](../../rules/architecture.md) and [account boundaries](../../rules/api-security.md) to choose where contracts, handlers, state and routes belong.
3. Reuse the existing API transport, feature flags and shared Gameplay rules as applicable. For pushed updates, read the [realtime rules](../../rules/realtime.md). For persisted changes, use the [migration skill](../create-migration/SKILL.md).
4. Use the [React page recipe](../add-react-page/SKILL.md) for new or changed screens and the [testing guide](../testing-guide/SKILL.md) to verify the spec through its usual entry point.
