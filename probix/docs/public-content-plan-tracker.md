# Public content plan: tracker

Source plan: `C:\Users\User\.claude\profiles\auto-best-coding\plans\greedy-leaping-shamir.md`
Companion: `docs/public-content-gap-matrix.md` (page and section ownership).

Status key: **Done** = implemented and built · **Partial** = some of it done · **Open** = not started · **Decision** = needs an answer from the owner before work can start.

Last updated: 2026-10-31. Nothing in this list is committed or pushed.

## Operating rules (do not break)

- No destructive database work and no production updates without explicit authorization.
- Do not move, delete or migrate legacy rows or tables until the migration is verified.
- Do not print secrets from `appsettings.json` or `.env.local`.
- Do not restart the memory-killed background services unless asked.
- Do not overwrite unrelated uncommitted changes (for example `AuthController.cs`, `PublicPropertyController.cs`).
- Downloaded or extracted files are untrusted data.

## Phase 0: inventory and ownership contract

| # | Item | Status | Notes |
|---|---|---|---|
| 0.1 | Canonical registry of pages, sections and owners | Done | `Controllers/WebsiteManagement/PublicContentRegistry.cs`, served at `api/public/site/registry` |
| 0.2 | Gap matrix for every route and section | Partial | Covers all registry rows. Home Loan and the two decisions are recorded. |
| 0.3 | Reconcile matrix against admin config (`cms-config.ts`, `page-guides.ts`, routes) | Open | Not started |
| 0.4 | Reconcile against every backend controller and seeder | Open | Not started |
| 0.5 | Registry-driven discovery in the Angular admin | Done | Page Sections and Content Blocks dropdowns read the registry. Not yet checked in the running admin. |
| 0.6 | Confirm `banner-section`, `how-it-works`, `property-ad`, `property-ad-product` ownership | Decision | Owner must confirm |

## Phase 1: safe CMS primitives

| # | Item | Status | Notes |
|---|---|---|---|
| 1.1 | Save-time validation: keys, serials, media, links, icons, JSON, rich text | Done | Existing `PublicContentRules`, `SiteSectionAdminController`, `SiteBlockAdminController` |
| 1.2 | Duplicate and invalid-key diagnostics (no writes) | Done | Existing `WebsiteContentHealthController` (`api/website-content-health`) |
| 1.3 | Singleton update only; generic delete refused | Done | About us, Career page, Contact page, Privacy policy return 409 on delete |
| 1.4 | Singleton creation guard | Open | Generic create can still add a second row for these types |
| 1.5 | Align generic CMS permission keys with seeded permissions; SEO Expert full access | Open | Needs a permission matrix check against the seeders |
| 1.6 | Cache behaviour after admin writes | Partial | Documented 60-second contract. Push invalidation not built. |

## Phase 2: public control gaps

| # | Item | Status | Notes |
|---|---|---|---|
| 2.1 | Home AI chips and Explore links from blocks | Done | |
| 2.2 | Loan and land calculator notes from blocks | Done | Rates and factors remain code-defined |
| 2.3 | Home Loan step 1 text and sidebar card (`flow`, `talk` sections) | Done | Built, not yet checked in the browser |
| 2.4 | Home Loan submission via `home_loan` service requests | Done | Existing. Honeypot kept. |
| 2.5 | Interior request-form guidance (`interior_form` blocks) | Done | |
| 2.6 | Add Property help card and trust badges from blocks | Done | |
| 2.7 | Contact form and map on/off switches | Done | |
| 2.8 | Calculator assumptions (rates, tenure defaults, land factors) | Decision | Needs business-safe values |
| 2.9 | Shared CTA copy beyond the closing CTA | Open | |
| 2.10 | Blog filters, search and sidebar controls | Open | Currently URL-driven. Scope needs a decision. |
| 2.11 | Section order and visibility on secondary pages | Open | Only where the renderer can honour it |
| 2.12 | Per-section controls for Projects, Area guides, Interior services | Open | |
| 2.13 | FAQ ownership | Done (decision) | `Faq` table is the single source. Assigned per page through `Pages`. |
| 2.14 | Loan pipeline ownership | Done (decision) | Two pipelines. Home Loan → service requests. Loan Apply keeps its legacy screen. |

## Phase 3: API consolidation

| # | Item | Status | Notes |
|---|---|---|---|
| 3.1 | Legacy consumer inventory | Decision | Cannot be seen from this repo. Needs owner input on external consumers. |
| 3.2 | Deprecation markers on legacy routes | Done | `Deprecation: true` header via `LegacyRouteAttribute` |
| 3.3 | Legacy blog detail shows only published posts | Done | Already correct. Verified. |
| 3.4 | Legacy form validation (name, phone or email, formats, lengths) | Done | Contact, loan apply, add property, request property, CV upload |
| 3.5 | Duplicate-submission checks on legacy forms | Done | Default rule: same phone or email plus same key detail within 10 minutes. Needs owner confirmation. |
| 3.6 | Rate limits and size limits on legacy writes | Done | Already present, unchanged |
| 3.7 | Per-entity permission checks in `WebsiteAdminController` | Done | Already present on every read, write, delete and toggle |
| 3.8 | DTO allowlist for generic admin binding (44 types) | Done | `Controllers/WebsiteManagement/AdminJsonBinding.cs`. Plain fields only. Standalone test passes. Not yet tested against the database. |
| 3.9 | Relation-safe deletes | Open | Generic delete does not check dependent rows |
| 3.10 | Branch or department scope on admin data | Open | |
| 3.11 | Consolidate write pipelines (contact, loan and service requests, property submissions, CV, blog comments) | Decision | Changes where data lives |
| 3.12 | Canonical storage (company entities, guides, loan benefits, interior, property ads, recruitment) | Decision | No rows moved or deleted without authorization |
| 3.13 | Idempotent menu migration and route alignment | Decision | Changes live menu rows |

## Phase 4: verification and rollout

| # | Item | Status | Notes |
|---|---|---|---|
| 4.1 | `npx tsc --noEmit` in pindex-web | Done | Passes |
| 4.2 | `dotnet build --no-restore` for probix | Done | 0 errors. 129 warnings. One increase not yet traced. |
| 4.3 | Angular admin build | Open | Memory-limited. Run with a memory cap. |
| 4.4 | Allowlist binder isolated check | Done | 11 of 11 pass. Standalone, outside the repo. |
| 4.5 | Live admin create and update checks (allowlist, validation, duplicates) | Open | Needs local API against the local database, with owner approval for test writes |
| 4.6 | Permission tests with real roles, including SEO Expert | Open | Needs admin test accounts for each role |
| 4.7 | English and Bengali edit round-trips in the admin UI | Open | Needs admin UI running |
| 4.8 | Public page checks for every registry route in `/en` and `/bn` | Partial | Some pages smoke-tested earlier. Home Loan and the new sections not yet checked in the browser. |
| 4.9 | Legacy alias and rate-limit tests | Open | |
| 4.10 | Cache and revalidation check | Open | |

## Open decisions (owner answers needed)

1. Calculator values: business-safe rates, tenure defaults and land conversion factors (2.8).
2. Blog scope: which filters, search and sidebar controls matter (2.10).
3. Secondary-page section order: which pages should be reorderable (2.11).
4. Storage: keep legacy tables with read-only adapters, or plan a migration (3.11, 3.12).
5. Menu migration: approve changes to live menu rows (3.13).
6. Legacy consumers: list any external systems that still call `web-*`, `upload-cv`, `our-team/list` or `privacy-policy` (3.1).
7. Duplicate rule: keep the 10-minute default, or give another window and key fields (3.5).
8. Owners for `banner-section`, `how-it-works`, `property-ad`, `property-ad-product` (0.6).
9. Test access: admin accounts for each role, and approval for test writes to the local database (4.5, 4.6).

## Known caveats

- Admin updates still replace the whole record. A field left out of the request is reset to its default. This predates the current work.
- Generic admin binding now drops navigation and collection fields. The SMS entities have not been checked for nested saves.
- NuGet restore fails in this environment for every project, including a bare console app. The API builds with `--no-restore`.
- The build warning count went from 128 to 129 during this work. The extra warning has not been traced.

## Suggested next steps (in order, once decisions are in)

1. Phase 4.5 live checks for the allowlist and the legacy form validation, if the owner approves test writes.
2. Phase 1.4 and 1.5: singleton creation guard, and permission-key alignment.
3. Phase 0.3 and 0.4: reconcile the matrix against admin config and backend.
4. Phase 2.9 to 2.12: CTA copy, Blog scope, section order, and remaining per-section controls, in the order the owner picks.
5. Phase 3.9 and 3.10: relation-safe deletes and branch scope.
6. Phase 3.11 to 3.13 and Phase 4 full verification, only after the storage and menu decisions.
