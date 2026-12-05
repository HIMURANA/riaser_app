# Public content gap matrix

Source of truth for page and section keys: `Controllers/WebsiteManagement/PublicContentRegistry.cs`
(served at `GET api/public/site/registry`). This document records ownership and status for the
rendered public pages. Update it when the registry changes.

Kinds: `section` = heading, visibility and order are read from a `SiteSection` row, editable in Page Sections.
`blocks` = repeatable `SiteBlock` rows, editable in Content Blocks. `dedicated` = its own admin screen.
`static` = intentional code/i18n content. `settings` = site settings screen.

## Registry pages

| Page key | URL (en/bn) | Owner | Section key | Kind | Admin control | Status |
|---|---|---|---|---|---|---|
| home | `/` | Website | ai | section + blocks | Page Sections + Content Blocks | Heading/visibility/order editable. Prompt chips from blocks (fallback: built-in three). |
| home | | | areas | section | Page Sections | Editable heading/visibility/order. |
| home | | | exclusive | section | Page Sections | Editable heading/visibility/order. |
| home | | | help | section | Page Sections | Editable heading/visibility/order; groups four block lists. |
| home | | | stats | section | Page Sections + Content Blocks | Blocks supported. |
| home | | | testimonials | section | Page Sections | Items from Testimonials table. |
| home | | | partners | section | Page Sections | Items from Partners table. |
| home | | | faq | section | Page Sections | Items from FAQ table; FAQ ownership open (see decisions). |
| home | | | explore | section + blocks | Page Sections + Content Blocks | Heading/subtitle CMS-backed. Featured links from blocks above the database-driven groups. |
| home | | | help_audience / help_pillars / help_steps / help_payment | blocks | Content Blocks | Editable. |
| add-property | `/add-property` | Submission | how | section | Page Sections + Content Blocks | Editable. |
| add-property | | | trust | blocks | Content Blocks | Trust badges from CMS, hard-coded fallback. |
| add-property | | | guide | blocks | Content Blocks | First block replaces the help card heading and text. |
| properties | `/properties` | Product | results | static | none (Product owns listing data) | Listing filters/layout not CMS-controlled. Intentional. |
| projects | `/projects` | Website | results | dedicated | Projects screens | Per-section visibility/order not yet controlled. |
| area-guides | `/area-guides` | Website | results | dedicated | Area guide screens | Editorial ordering/CTA not yet controlled. |
| property-guide | `/real-estate-solutions` | Website | results | dedicated | Property guide screens | Route name differs from key (intentional). |
| loan-calculator | `/loan-calculator` | Website | calculator | blocks | Content Blocks | Explanatory notes from blocks below the calculator. Rates/assumptions remain code-defined. |
| land-calculator | `/land-area-calculator` | Website | calculator | blocks | Content Blocks | Explanatory notes from blocks below the calculator. Units/conversion factors remain code-defined. |
| home-loan | `/home-loan` | Website | loan_why | blocks | Content Blocks | Sidebar "why us" cards. Submissions go to the service-request pipeline (`home_loan`). |
| home-loan | | | flow | section | Page Sections | Step 1 heading/text of the lead flow; empty falls back to built-in copy. |
| home-loan | | | talk | section | Page Sections | Sidebar talk card heading/text; phone and WhatsApp still from Contact settings. |
| interior | `/interior` | Website | interior_why | blocks | Content Blocks | Editable. |
| interior | | | interior_process | blocks | Content Blocks | Editable. |
| interior | | | interior_form | blocks | Content Blocks | Request-form guidance under the process steps. |
| blog | `/blog` | Website | results | dedicated | Blog screens | Filters/pagination/sidebar not CMS-controlled. |
| about | `/about-us` | Company | story | dedicated | About screens | Route name differs from key (intentional). |
| career | `/career` | Company/Recruitment | core_values | blocks | Career values screen | Editable. |
| career | | Recruitment | jobs | dedicated | Recruitment (jobs) | Owned by Recruitment. |
| contact | `/contact-us` | Company | hours | settings | Contact settings | Route name differs from key (intentional). |
| contact | | Website | form | section | Page Sections | Form title/subtitle CMS-backed (fallback: built-in copy); can be switched off. |
| contact | | Website | map | section | Page Sections | Map can be switched off; address/map link still from Contact settings. |
| privacy | `/privacy` | Company | policy | dedicated | Privacy screen | Editable. |
| site-closing | shared component | Website | advisor_cta | section | Page Sections | Shared closing CTA, CMS-backed. No route of its own. |

## Not in the registry (intentional)

- `/login`: placeholder until authentication is a separate product decision.
- `/property-id/[code]`, not-found and error pages: runtime surfaces, not Website Management content.
- Property listing data, property detail pages and property inquiries: Product-owned.
- Recruitment job circulars and candidate data: Recruitment-owned.

## Open decisions

1. Decided: FAQ ownership. The `Faq` table is the single source; each FAQ is assigned to pages through its `Pages` field. No FAQ-style `SiteBlock` is added.
2. Decided: loan leads stay in two pipelines. Home Loan submits to service requests (`home_loan`). The legacy Loan Apply entity keeps its own admin screen until its data is migrated and verified.
3. Admin mappings to confirm: `banner-section`, `how-it-works`, `property-ad` and `property-ad-product`.

## Legacy aliases

Legacy `/web-*`, `/privacy-policy`, `/our-team/list` and `/upload-cv` endpoints remain active compatibility
paths. Consumers are not yet inventoried. See Phase 3 item 1.
