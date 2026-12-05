# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

ProBix is an ASP.NET Core 8 Web API (single project, `ProBix.csproj`, no separate test project) backing a real-estate/property CRM. It serves an Angular frontend (CORS-allowed origins in `Program.cs` include `localhost:4200` and `propertyindexbd.com`) and integrates with ZKTeco biometric attendance devices.

## Commands

```
dotnet restore
dotnet build
dotnet run                     # runs on http://localhost:5189 (see Properties/launchSettings.json), opens Swagger UI
```

EF Core migrations use the `dotnet-ef` local tool declared in `.config/dotnet-tools.json`:

```
dotnet tool restore                                   # first time, installs dotnet-ef locally
dotnet ef migrations add <Name>
dotnet ef database update
```

There are no automated tests in this repo currently.

## Architecture

### Layering: Controllers → Repository<T> → AppDbContext

Most CRUD goes through a generic `Repository<T> : IRepository<T>` (`Repository/Repository.cs`) registered as an open generic (`AddScoped(typeof(IRepository<>), typeof(Repository<>))`), so any controller can inject `IRepository<SomeEntity>` for basic Get/Add/Update/Delete without writing a new repository. `UpdatePartialAsync<E, TDto>` does reflection-based partial updates (copies non-null DTO properties onto the tracked entity, skipping keys/FKs) — this is the standard pattern for PATCH endpoints across controllers.

Domain-specific query logic that doesn't fit the generic repo lives in dedicated repositories: `IUserRepository`/`UserRepository` (role/menu lookups), `ILeadRepository`, `IProductRepository`, `IReportRepository`.

Controllers largely follow one convention (see `Controllers/Master/AreaController.cs` as the reference shape): `GET` (list), `PUT` (create), `PATCH` (partial update via `UpdatePartialAsync`), `DELETE("{id}")`, each wrapped in try/catch returning `Ok(new { success, message/data })` or `StatusCode(500, ...)`. Every endpoint requires login by default (fallback policy); master-data writes need the `master_data` permission.

### Entities and persistence

Database: **PostgreSQL 18** via `Npgsql.EntityFrameworkCore.PostgreSQL` (moved from SQL Server). Every string column is `citext` (set globally at the end of `AppDbContext.OnModelCreating`) so comparisons, `Contains` searches and unique indexes stay case-insensitive like the old SQL Server collation; don't give string columns another store type. Raw SQL must use PostgreSQL syntax: double-quoted identifiers (`"Id"` is mixed case), no `[brackets]`/`dbo.`. Seeders that insert explicit Ids call `ResetIdentitySequenceAsync<T>()` (`Data/PostgresIdentityExtensions.cs`) afterwards instead of `SET IDENTITY_INSERT`. Migrations start from `Migrations/*_InitialPostgres`; the old SQL Server history is in `Migrations_SqlServerArchive/` (not compiled). One-off data copy from the old SQL Server DB: `../tools/ProBix.DataMigrator`.

Entities live under `Entity/{Auth,Lead,Leave,Master,Messaging,Product,TimeClock}` and inherit `BaseEntity` (`Id`, `CreatedBy`, `CreatedAt`, `UpdatedBy`, `UpdatedAt` — timestamps are Unix milliseconds/seconds, not `DateTime`). `AppDbContext.SaveChangesAsync` auto-stamps these fields on Added/Modified entries by reading the current user id from the JWT `NameIdentifier` claim (via `IHttpContextAccessor`), falling back to the first `IsSuper` user if there's no authenticated context (e.g. background services, seeders).

Fluent config classes under `Data/Configurations` (`IEntityTypeConfiguration<T>`) are auto-discovered via `modelBuilder.ApplyConfigurationsFromAssembly(...)` in `AppDbContext.OnModelCreating` — add new entity configuration there rather than registering it manually.

`Data/Seeders/DbSeeder` and `Data/Seeders/MenuPermissionSeeder` run on every app startup (in `Program.cs`) and must stay idempotent: `MenuPermissionSeeder` back-fills a `MenuPermission` row for every `(Menu, Role)` pair that doesn't already exist, defaulting all access flags to false.

### Auth and permissions

JWT signing is custom, not the default ASP.NET Identity: `Service/KeyManagementService` generates/loads an RSA keypair from `rsa_key.xml` at the repo root (not from `appsettings.json`'s `JwtSettings:Key`, which is unused for signing) and exposes a JWKS endpoint (`GET /api/auth/keys`) for verification. Tokens carry `sub` (user id) and an optional `user_role_id` claim set only after `role/select`.

A `User` can hold multiple `UserRole`s (per branch); the active one is selected via `POST /api/auth/role/select`, which mints a new token embedding that `user_role_id`.

**Authorization is fully data-driven — never compare role ids, department ids or access levels in code.** Rules:
- Default-deny: a fallback policy in `Program.cs` requires an authenticated user everywhere. Public endpoints (website `api/public/*`, webhooks, ZKTeco `iclock`, login/signup/OTP/keys) must carry `[AllowAnonymous]`.
- Every decision reads `menu_permission` rows (content key × read/write/delete/print × `data_scope` own/branch/all, per role), edited in the Role Permission screen. Single entry point: `IMenuPermissionChecker` (`Service/MenuPermissionChecker.cs`, cached per role in `IMemoryCache`; call `Invalidate()` after changing roles/menus/permissions). Super users pass every check.
- Gate an action with `[RequirePermission(key, EPermissionType.X)]` (`Service/Access/RequirePermissionAttribute.cs`) or `this.HasPermissionAsync(key)` (HTTP method picks the flag). Row visibility: `this.DataScopeAsync(key)` in controllers, `RowAccess.ForAsync(db, userRole, scopeKey, poolKey)` in repositories/singletons (`Service/Access/RowAccess.cs`).
- Rules that are not a screen are permission-only keys (`Menu.IsMenu = false`, group "Access Rules"), listed in `Service/Access/AccessKeys.cs` and created by `Data/Seeders/AccessKeySeeder.cs`. `pool_*` keys are **user pools** ("who is a sales advisor / data collector / HR"): use `InPoolAsync`, `RowAccess.RolesWith(db, key)` or `GET api/User/with-permission?key=` for team/assignee lists. Pools are not privileges: super users are not members and they are ignored by the role-assignment escalation check.
- To add a rule: add the constant + display name to `AccessKeys.PermissionOnly`, restart (the seeder creates the row for every role, all off), grant it in Role Permission. `AccessKeySeeder` also holds the one-time backfill that translated the old hard-coded department/level rules; it never re-runs for an existing key, don't extend it with new id rules.
- **Every endpoint declares its permission** (`Service/Access/EndpointPermissionValidator.cs`): `[RequirePermission(key)]` (controller or action; closest wins; without a type the HTTP method picks the flag), `[SelfService("reason")]` (own data only: clock-in, own leave, profile, pickers), `[PermissionCheckedInCode("reason")]` (key known only at run time) or `[AllowAnonymous]`. In Development the app refuses to start otherwise; `dotnet run -- --list-unguarded` lists offenders.
- **Business lines**: `purpose_sell` / `purpose_rent` / `purpose_land` (read). `RowAccess` applies them to every lead/product query (`ApplyPurposeToLeads`, `ApplyToProducts`); reports use `this.BusinessLinesAsync(db)`. Lead/product by-id endpoints check `CanSeeLeadAsync` / `CanSeeProductAsync` (scope + line) so ids can't be guessed.
- **Workflow steps**: `lead_stage_*` (`AccessKeys.LeadStages`, checked in `PUT Lead/progress` and KYC edit) and `product_step_*` (`AccessKeys.ProductSteps`, checked in `PUT Product/onboard-activity`), write flag. Assign/transfer need `assign_lead` write.
- `PUT api/role-permissions` rules: no editing your own selected role; a non-super admin can't newly grant a flag or widen a scope beyond their own role (existing grants are kept; pools exempt); the `version` from GET must still match (else 409); `updated_by` is set and changes are logged. Rows (data scope) only matter on `AccessKeys.ScopedKeys`.
- Menus, menu groups and roles are managed at run time: `api/menu-admin` (`menu_management`, `menu_group_management`; a new menu gets a row per role, all off; keys used by code can't be deleted) and `api/Role`.
- Guards: `POST role/assign` refuses a role with any flag or wider scope the caller lacks (`FindEscalationAsync`); a non-super user can't edit their own role's permissions; only a super user changes a super user's password.

`GET /api/auth/menus` returns the menu tree (incl. permission-only keys and `data_scope`) for the selected role; the Angular app uses it for `MenuStore.hasPermission / dataScope / inPool` and a route guard (`PermissionGuard`, fed by `GET api/Role/screen-routes`). `GET api/Role/pools` maps role id → pools for front-end user pickers.

`appsettings.json` currently contains a live DB connection string and third-party API key committed directly (no user-secrets/env-var indirection) — treat that file as sensitive and don't casually paste its contents elsewhere.

### Attendance / TimeClock (ZKTeco integration)

Two `BackgroundService`s coordinate biometric device sync (device IPs configured in `TimeClockSettings.DeviceIps`, `Service/*`):

- `ZkTecoStreamService` is only active 8:00 AM - 5:00 PM local time (sleeps until the next window otherwise) and polls all configured devices every 2 minutes, recording only the **first** punch of the day per user as `TimeClock.ClockStartTime` — later punches the same day are ignored, and pending `ManualPunchRequest`s of type ClockIn/PreClockIn are auto-cancelled once a real device punch arrives.
- `MidnightSyncService` starts at 23:00 local time and retries every 5 minutes until 6:00 AM the next day.
- On the first poll of each day's active window, `ZkTecoStreamService` also runs a catch-up pass (same close-out logic as `MidnightSyncService`) in case the previous night's sync never resolved a shift.

Both close-out paths share `AttendanceCloseOutHelper.CloseOpenTimeClocksAsync`, which encodes a strict rule: only `TimeClock` rows whose punch-in date is **strictly before today** are eligible to be closed, and only when a matching device punch for that exact date is found (its timestamp becomes `ClockEndTime`) — there is no default/guessed punch-out time; a past-day row with no matching punch is simply left open. Rows dated *today* are never touched by this helper (an employee may still punch out before midnight), which is why `MidnightSyncService`'s retry loop keeps running past midnight: once a shift's date rolls from "today" to "past", the very next 5-minute retry picks it up.

Both services broadcast changes over SignalR via `IHubContext<TimeClockHub>` using the event name `timeclockhub:update`, hub mapped at `/api/timeclockhub`. `TimeClockHub.OnConnectedAsync` pushes the caller's current-day timesheet and pending manual punch requests immediately on connect. A separate `ChatHub` (`/chathub`) handles messaging (`Conversation`/`Message` entities) independently.

JWT auth for SignalR is bearer-header-less: the `OnMessageReceived` handler in `Program.cs` pulls the token from the `access_token` query string specifically for `/chathub` and `/api/timeclockhub` paths, since browsers can't set headers on WebSocket upgrade requests.

### Master data cache

`MasterDataCacheService` (singleton) caches reference/lookup data (areas, branches, cities, developer companies, measurement units, zones, property types) and dashboard aggregate counts in `IMemoryCache`. Being a singleton, it creates a new DI scope per build (`_serviceProvider.CreateScope()`) to get a scoped `AppDbContext` rather than holding one directly. Call `RefreshCacheAsync()` after mutating any of the cached master-data tables so stale data doesn't linger.

### File uploads

Static files are served from `uploads/` at `/uploads` (configured in `Program.cs` with explicit CORS headers for `propertyindexbd.com`), separate from `wwwroot/uploads/...` used for some product follow-up assets. New upload endpoints should follow the existing pattern of writing into `uploads/` with a GUID filename (see `Model/FileUploadRequest.cs` / `Controllers/AttachmentController.cs`).

### Public property submissions & public listing API

See the root `CLAUDE.md` §16 for the full design. Quick map: entities `Entity/Submission`, services `Service/Submission` (`SubmissionService`, `SubmissionClassifier`, `AmenityCatalog`, `SubmissionImageStorage`, `PropertyTextParser` for OpenAI), controllers `Controllers/Submission` (`PublicPropertySubmissionController`, `PublicPropertyController`, `PropertySubmissionController`), rate-limit policies `public-submit` / `public-ai` / `public-lookup` / `public-read` in `Program.cs`. Conversion hooks into `ProductController.AddProductBasicInfo` via `submission_id`. Public DTOs are hand-shaped anonymous objects with snake_case keys — never return entities from `api/public/*`. To test locally without touching the real DB, point env var `ConnectionStrings__DefaultConnection` at a local PostgreSQL (e.g. `docker run -p 55432:5432 -e POSTGRES_PASSWORD=... postgres:18`); `dotnet ef migrations add` must also be run with that (or a dummy Npgsql) connection string.

### Public listing search snapshot
`GET api/public/properties` and `.../filters` are served from `Service/Listing/PublicListingStore` (singleton in-memory snapshot of published properties, refreshed every 45 s when the change stamp moves; `Invalidate()` forces it). Filter/sort/related logic: `ListingSearch`, params: `PublicListQuery`. Never return entities from `api/public/*`. Rate limiter policies `public-read`/`public-lookup` skip callers presenting `X-Internal-Key` = `Public:InternalKey` (the Next.js server). When adding a field to the cards, add it to `ListingItem` + the snapshot build + `Card()` in `PublicPropertyController`.
