# ProBix.DataMigrator: SQL Server to PostgreSQL cutover

One-off tool that copies all ProBix data from the old SQL Server database into the PostgreSQL schema
created by the `InitialPostgres` EF migration. It runs in **one transaction** (all or nothing), resets every
identity sequence past `MAX(Id)`, and compares row counts per table at the end (exit code 1 on mismatch).

What it converts:
- SQL Server JSON text for `List<int>` / `List<string>` columns (`off_day`, `device_ips`, `products`,
  `property_ids`, `query_assignee_ids`) becomes native PostgreSQL arrays.
- `datetime2` values on `timestamptz` columns are marked UTC (the app writes them with `DateTime.UtcNow`).
- NUL (`\0`) characters, which PostgreSQL text cannot hold, are removed (count reported).
- Columns are matched by name, case-insensitively. Missing/extra columns are reported; a required target
  column missing in the source stops the run before anything is written.

## Cutover runbook

1. **Freeze writes.** Stop the API (and its background jobs) so no data changes during the copy.
2. **Back up SQL Server** (full `.bak`). The tool only reads from it, but keep the backup for rollback.
3. **Create the PostgreSQL database** (PostgreSQL 18). The user running step 4 needs CREATE on the database
   (the migration runs `CREATE EXTENSION citext`) or create the extension as superuser first.
4. **Create the schema** from `probix/`:
   ```powershell
   $env:ConnectionStrings__DefaultConnection = "Host=...;Port=5432;Database=probixdb;Username=probix;Password=..."
   dotnet tool restore
   dotnet ef database update
   ```
   Do **not** start the API yet. Its seeders would insert rows, and then you need `--truncate`.
5. **Dry run**, then **copy**, from `tools/ProBix.DataMigrator/`:
   ```powershell
   $env:PROBIX_SOURCE = "Server=...;Database=ProBixDb;User Id=...;Password=...;TrustServerCertificate=True"
   $env:PROBIX_TARGET = "Host=...;Port=5432;Database=probixdb;Username=probix;Password=..."
   dotnet run -- --dry-run
   dotnet run            # add --truncate if the target already has rows
   ```
   Superuser (or a role granted `SET` on `session_replication_role`): foreign-key checks are switched off for the copy.
   Otherwise the tool copies parent tables before child tables. That path needs no extra rights, but dangling foreign keys in
   the source make it fail. Fix those rows first, or run as superuser.
6. **Point the API at PostgreSQL**: set `ConnectionStrings__DefaultConnection` (IIS: `web.config` `<environmentVariable>`),
   start it, and check login, lists, search and creating a record.
7. **Rollback** = point the old (SQL Server) build back at the untouched SQL Server database.

Tested end to end against a local SQL Server copy of the current schema, seeded by the app, copied into PostgreSQL 18.7 both as
superuser and as a non-superuser role: 161 tables, row counts match, sequences continue correctly, Unicode (Bengali) preserved.
