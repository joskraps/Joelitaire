---
name: query-patterns
description: Implement account-scoped read queries and pagination with EF Core in Joelitaire.
---

# Query patterns

- Start with inline LINQ on the owning module's DbContext and use AsNoTracking for entity reads. Project to the response shape and forward cancellation to asynchronous EF operations.
- Scope reads to the authenticated account or room membership when required. Across modules, use a public reader contract such as SoloResultsReader instead of accessing another module's DbContext.
- Bound pages, validate page arguments, and order deterministically before paging. Match the spec for older records and ordering ties. See the Profile SoloHistory slice for the existing IPageQuery and validator example.
- Use the existing ISpecification and Matching support when the same meaningful query criteria are reused. See the [database rules](../../rules/database.md) and [API conventions](../../rules/api-conventions.md).
