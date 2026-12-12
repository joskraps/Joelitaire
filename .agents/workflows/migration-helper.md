# Migration helper

Use the [create-migration skill](../skills/create-migration/SKILL.md) to scaffold and review an EF Core migration. Test it on a fresh SQL Server database and a representative restored copy when the change affects existing data. Use the migrator for preview and application.

```powershell
dotnet run --project src/Host/Joelitaire.DbMigrator -- list-pending
dotnet run --project src/Host/Joelitaire.DbMigrator -- apply
```

Aspire runs the migrator before the API. For standalone apply, select the target through `ConnectionStrings__joelitaire` with schema-change credentials. Check that the pending list is empty, rerunning is safe, the API is ready, and affected existing data is intact. [SQL Server migrations spec](../../specs/database-migrations.spec.md)
