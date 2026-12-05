# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

Probix is an Angular 20 admin web app for a real-estate business (property listings, leads, product/portfolio management, HR time-clock/attendance, and leave management). It's built on the "Freya" PrimeNG admin template (`package.json` name is still `freya-ng`) and talks to a backend at `propertyindexbd.com:8088`.

## Commands

```bash
npm start                # ng serve — dev server at http://localhost:4200, proxies via proxy.conf.json
npm run build            # production build (base-href /probix/, no output hashing) -> dist/freya-ng
npm run watch            # incremental dev build, watch mode
npm run format           # prettier --write across **/*.{js,mjs,ts,mts,d.ts,html}
npm test                 # ng test (Karma/Jasmine)
```

Run a single spec file with `ng test --include='**/login.spec.ts'` (Karma still launches a browser for the whole run).

There is no separate lint script in package.json; run ESLint directly with `npx eslint .` if needed (config in `eslint.config.js`).

## Architecture

### Entry point is at `src/`, not `src/app/`

Angular's root wiring (`app.component.ts`, `app.config.ts`, `app.routes.ts`) lives directly under `src/`, while all feature code lives under `src/app/`. `AppComponent` calls `MasterDataStore.loadAll()` on init to warm shared lookup data before anything renders.

Path alias `@/*` maps to `src/app/*` (see `tsconfig.json`). Always prefer `@/...` imports over relative `../../..` paths for anything outside the current feature folder.

### State: NgRx Signal Store, one store per domain

State lives in `src/app/store/{lead,master,user}/*.store.ts` built with `signalStore` (`withState`/`withComputed`/`withMethods`, `providedIn: 'root'`). Stores call `HttpClient` directly inside `withMethods` (no separate NgRx effects layer) and use `patchState` for updates. `rxMethod` from `@ngrx/signals/rxjs-interop` is used where a store needs to react to an observable stream.

Key stores:
- `MasterDataStore` — reference/lookup data (areas, branches, cities, departments, developer companies, measurement units, zones, property types), loaded once app-wide.
- `MenuStore` — the logged-in user's menu tree and permission flags; also the source of truth for permission checks (see below). Persists to `localStorage` under `ELocalStorageKeys.MENUS`.
- `UserRoleStore`, `UsersStore` — role selection and user list state.
- `lead/lead.store.ts`, `lead/lead-source.store.ts` — lead-management domain state.

### Auth & permissions

- `AuthService` (`src/app/auth/services/auth.service.ts`) stores the JWT in either `LocalStorageService` or `SessionStorageService` (from `ngx-webstorage`) depending on "remember me", decodes it with `jwt-decode`, and is the source for `getCurrentUserId()`.
- `authInterceptor` (`src/app/core/interceptors/auth.interceptor.ts`) attaches the bearer token to outgoing requests by reading from both storages.
- `AuthGuard` (`src/app/core/interceptors/guards/auth.guard.ts`) gates the whole authenticated route tree in `app.routes.ts`; for `/auth/*` routes it only checks token expiry, otherwise it also requires a `user_role_id` claim.
- Permissions are **content-key based**, not route-based: `ContentKeyEnum` and `PermissionEnum`/`PermissionType` (`src/app/core/models/permission.model.ts`) define the known feature keys (`dc_form`, `lead_manage`, `assign_lead`, etc.) and permission types (`read`/`write`/`delete`/`print`). Templates guard UI with `menuStore.hasPermission(contentKeyEnum.X, permissionEnum.Write)` inside `@if` blocks — search existing `.html` files for this pattern before adding a new permission-gated feature. Login is a multi-role flow: after password auth, a user with more than one role is routed to `/auth/roles` to pick one before menus/permissions are loaded.

### Routing

`src/app.routes.ts` is the single top-level route table. Nearly every feature route is lazy-loaded via `loadComponent`/`loadChildren` (dynamic `import()`), nested under one `AppLayout` shell guarded by `AuthGuard`. Follow this pattern for new top-level features: add a lazy entry here rather than eagerly importing feature modules. Feature areas each keep their own `*.routes.ts` (e.g. `lead-management/routes/lead.route.ts`, `product/routes/product.routes.ts`, `leave/leave.route.ts`).

### Feature module layout

Each domain under `src/app/<feature>/` follows: `components/<name>/<name>.ts|.html|.scss(.spec.ts)`, `models/*.model.ts`, `services/*.service.ts`, and (where routed independently) `routes/*.routes.ts`. Domains present: `lead-management`, `product`, `leave`, `report`, `time-clock`, `user`, `dashboard`, `apps` (blog/chat/files/kanban/mail/tasklist demo apps from the template), plus template scaffolding under `pages/` (uikit, blocks, landing, auth pages, etc.) that mostly should NOT be extended for real features — put new business features in a domain folder, not under `pages/`.

`shared/` holds cross-domain building blocks: pipes (`user-name`, `bdt-amount`, `lead-source`, `mou-short-name`, `option-label`, `property-type-name`), `services/common.service.ts`, `services/attachment.service.ts`, `services/signalr.service.ts`, and `validators/option.validator.ts`.

### Real-time updates

`SignalRService` (`src/app/shared/services/signalr.service.ts`) opens one hub connection to `${apiBaseUrl}/timeclockhub` (token via `accessTokenFactory`) and exposes `attendance$`, `pendingRequests$`, and `onLeaveRefresh$` as `BehaviorSubject`-backed observables for live attendance/leave updates. Components that need live data subscribe to these rather than opening their own hub connections.

### Environment config

`src/app/environments/environment.ts` holds `apiBaseUrl` and `mediaUrl` (both currently pointed at the same `propertyindexbd.com:8088` host for local dev — commented-out lines show the localhost/LAN alternatives). There is no separate `environment.prod.ts` wired into `angular.json` file replacements; production builds currently reuse this file, so don't assume environment-based branching happens automatically at build time.

### Styling

SCSS is the default component style (`angular.json` schematics), plus Tailwind v4 (`@tailwindcss/postcss`, `tailwindcss-primeui`) and PrimeUI theming (`@primeuix/themes`, Aura preset with `.app-dark` selector) configured in `app.config.ts` via `providePrimeNG`. Layout-level SCSS variables live under `src/assets/layout/`.

## Conventions

- Angular component classes have **no suffix** (`Login`, not `LoginComponent`) — enforced by `@angular-eslint/component-class-suffix` with `suffixes: ['']`; selector prefix is `p-`/`p` (element/attribute). Some older files (e.g. `schedule-dialog.component.ts`) predate this and still use `Component` — don't propagate that pattern to new files.
- Prettier: 4-space indent, single quotes, no trailing commas, semicolons on, `printWidth` 250 (see `.prettierrc.json`). Run `npm run format` before committing significant changes.
- New components should be standalone (`imports: [...]` inline) matching the rest of the codebase — there are no NgModules for feature areas.
- API responses generally follow an `ApiResponse<T>` envelope (`{ success, data, message }`) — check `store/master/master.interface.ts` for the shape before adding new HTTP calls.

### Public property submissions inbox

`/product/submissions` (`product/components/submission-list` + `submission-detail`) lists owner submissions from the public website; "Convert to property" opens the DC form at `/product/data-collector/add?fromSubmission=ID` (prefilled from `GET /api/property-submissions/{id}/prefill`). Permission keys: `property_submissions`, `property_submission_assign`, `property_submission_convert` (see `ContentKeyEnum`). Roles need these granted in the role/menu permission screen before the actions appear. Details in the root `CLAUDE.md` §16.
