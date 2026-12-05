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

Controllers largely follow one convention (see `Controllers/Master/AreaController.cs` as the reference shape): `GET` (list), `PUT` (create), `PATCH` (partial update via `UpdatePartialAsync`), `DELETE("{id}")`, each wrapped in try/catch returning `Ok(new { success, message/data })` or `StatusCode(500, ...)`. Many endpoints have `[Authorize]` commented out — check before assuming a route is protected.

### Entities and persistence

Entities live under `Entity/{Auth,Lead,Leave,Master,Messaging,Product,TimeClock}` and inherit `BaseEntity` (`Id`, `CreatedBy`, `CreatedAt`, `UpdatedBy`, `UpdatedAt` — timestamps are Unix milliseconds/seconds, not `DateTime`). `AppDbContext.SaveChangesAsync` auto-stamps these fields on Added/Modified entries by reading the current user id from the JWT `NameIdentifier` claim (via `IHttpContextAccessor`), falling back to the first `IsSuper` user if there's no authenticated context (e.g. background services, seeders).

Fluent config classes under `Data/Configurations` (`IEntityTypeConfiguration<T>`) are auto-discovered via `modelBuilder.ApplyConfigurationsFromAssembly(...)` in `AppDbContext.OnModelCreating` — add new entity configuration there rather than registering it manually.

`Data/Seeders/DbSeeder` and `Data/Seeders/MenuPermissionSeeder` run on every app startup (in `Program.cs`) and must stay idempotent: `MenuPermissionSeeder` back-fills a `MenuPermission` row for every `(Menu, Role)` pair that doesn't already exist, defaulting all access flags to false.

### Auth and permissions

JWT signing is custom, not the default ASP.NET Identity: `Service/KeyManagementService` generates/loads an RSA keypair from `rsa_key.xml` at the repo root (not from `appsettings.json`'s `JwtSettings:Key`, which is unused for signing) and exposes a JWKS endpoint (`GET /api/auth/keys`) for verification. Tokens carry `sub` (user id) and an optional `user_role_id` claim set only after `role/select`.

Authorization is not attribute/policy-based beyond `[Authorize]`; access control is enforced ad hoc in controller/service code by comparing `Role.AccessLevel` and `Role.DepartmentId` against the caller's `UserRole` (see `MasterDataCacheService.BuildDashboardDataAsync` for the pattern of scoping queries down by department/access level). A `User` can hold multiple `UserRole`s (per branch); the active one is selected via `POST /api/auth/role/select`, which mints a new token embedding that `user_role_id`.

Menu-level permissions (`Menu`, `MenuGroup`, `MenuPermission`) gate frontend navigation/UI, not API authorization directly — `GET /api/auth/menus` returns the menu tree filtered by the caller's role permissions.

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

See the root `CLAUDE.md` §16 for the full design. Quick map: entities `Entity/Submission`, services `Service/Submission` (`SubmissionService`, `SubmissionClassifier`, `AmenityCatalog`, `SubmissionImageStorage`, `PropertyTextParser` for OpenAI), controllers `Controllers/Submission` (`PublicPropertySubmissionController`, `PublicPropertyController`, `PropertySubmissionController`), rate-limit policies `public-submit` / `public-ai` / `public-lookup` / `public-read` in `Program.cs`. Conversion hooks into `ProductController.AddProductBasicInfo` via `submission_id`. Public DTOs are hand-shaped anonymous objects with snake_case keys — never return entities from `api/public/*`. To test locally without touching the real DB, use a LocalDB database and env var `ConnectionStrings__DefaultConnection`; `dotnet ef migrations add` must also be run with a dummy connection string.

### Public listing search snapshot
`GET api/public/properties` and `.../filters` are served from `Service/Listing/PublicListingStore` (singleton in-memory snapshot of published properties, refreshed every 45 s when the change stamp moves; `Invalidate()` forces it). Filter/sort/related logic: `ListingSearch`, params: `PublicListQuery`. Never return entities from `api/public/*`. Rate limiter policies `public-read`/`public-lookup` skip callers presenting `X-Internal-Key` = `Public:InternalKey` (the Next.js server). When adding a field to the cards, add it to `ListingItem` + the snapshot build + `Card()` in `PublicPropertyController`.
