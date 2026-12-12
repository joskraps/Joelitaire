---
name: create-migration
description: Scaffold and verify an EF Core migration in Joelitaire's central SQL Server migrations project.
---

# Create a migration

Read the [database rules](../../rules/database.md). Work from the repository root. Restore the pinned EF tool and build against the current snapshots before scaffolding.

```powershell
dotnet tool restore
dotnet build Joelitaire.slnx
dotnet ef migrations add <Name> --project src/Host/Joelitaire.Migrations.SqlServer --startup-project src/Host/Joelitaire.Api --context <DbContext> --output-dir <Folder> --namespace <Namespace>
```

| DbContext | Folder | Namespace |
|---|---|---|
| AccountDb | Accounts | Joelitaire.Modules.Accounts.Migrations |
| EventingDb | Eventing | Joelitaire.Foundations.Eventing.Migrations |
| SoloDb | Solo | Joelitaire.Modules.Solo.Migrations |
| RaceDb | Race | Joelitaire.Modules.Race.Migrations |

Set `ConnectionStrings__joelitaire` and use the Development environment when resolving the API startup host for EF tooling. Review `Up`, `Down`, the snapshot, and generated idempotent SQL. Preserve prior migrations, their IDs, and the context's history table. Use the [migration workflow](../../workflows/migration-helper.md) to verify and apply.
