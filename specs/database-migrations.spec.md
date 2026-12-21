# SQL Server migrations

The Accounts, Eventing, Solo, and Race modules retain their DbContexts and model configuration. The SQL Server migrations project owns their existing migrations and one snapshot per context. Preserve migration IDs and history tables when moving files. The existing history tables are `__EFMigrationsHistory`, `__EventingMigrationsHistory`, `__SoloMigrationsHistory`, and `__RaceMigrationsHistory`.

The one-shot DbMigrator lists pending EF Core migrations with `list-pending` and applies them with `apply`. Apply uses a SQL Server session lock across the ordered batch. Eventing runs before Solo because it owns the outbox schema. The migrator prepares Hangfire's SQL schema and exits on failure. The API uses Hangfire storage without preparing its schema.

Aspire starts the migrator after SQL Server is ready. The API waits for successful migration completion. In deployed environments, provision the database and run the migrator with schema-change credentials before starting or upgrading the API. The runtime API can use separate, lower-privilege credentials.

The API readiness endpoint returns 503 when an EF migration is pending or a readiness dependency is unhealthy. The liveness endpoint does not check the database. Feature flags do not change migration execution or schema readiness.

Verify the complete history against a fresh SQL Server database and a restored copy of the current local database. Confirm that moving assemblies adds no schema changes, an already-current database stays current, and an outstanding migration can be applied and rerun. Check that a failed migration blocks API startup in Aspire.

## Verification

- The 42 migration and snapshot files were moved byte-for-byte. The pinned EF CLI reported no model drift and generated idempotent SQL for all four contexts.
- A fresh SQL Server database applied 19 EF migrations and created the Hangfire schema. A second apply reported zero pending migrations.
- A copy-only backup of the current local database was restored under a separate name. All four history tables were recognized immediately. Running the migrator preserved the counts and SHA-256 fingerprints of all 17 application tables and history tables.
- On the restored copy, rolling back the queue join-time migration created one pending migration. The isolated API returned 200 from `/alive` and 503 from `/health`. Applying the migration restored readiness and all 17 fingerprints matched again.
- A deliberate missing-assembly failure in Aspire prevented the API resource from starting.

The ranked abuse-protection migration adds nullable CooldownUntil to RankedRaceQueue. Existing waiting entries and ready offers remain intact. Apply the migration before starting the updated API.
