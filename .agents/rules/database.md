# Database

Joelitaire uses SQL Server and EF Core. Modules own their DbContexts and models. `src/Host/Joelitaire.Migrations.SqlServer` owns migrations and snapshots, grouped by context. Preserve existing migration IDs and history table names. `Joelitaire.DbMigrator` applies EF Core and Hangfire schema changes before the API starts. Aspire keeps SQL data on a named volume. [SQL Server migrations spec](../../specs/database-migrations.spec.md)

Treat persisted game snapshots as input from earlier versions when changing serialization, columns, or move handling. Match writers, workers and request handlers must observe the same concurrency rules. Store game state and the associated outcome together. Keep history queries account scoped and bound the number of rows returned.
