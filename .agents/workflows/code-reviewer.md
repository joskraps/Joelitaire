# Code review

Follow the scope of the requested review. Compare the change with the relevant spec first, then check the normal entry point, behavior for existing saves, server-owned state, and any account boundary. Run the relevant checks from the [testing guide](../skills/testing-guide/SKILL.md) where useful. Report actionable findings with file locations and state which acceptance paths remain unverified.

For visual or component changes, use the [frontend design rules](../rules/frontend-design.md) to check token reuse, component ownership, keyboard and focus behavior, and the interaction states covered by the spec.
