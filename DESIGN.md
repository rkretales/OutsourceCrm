# DESIGN.md - Outsource Company CRM (Harbor & Pine Outsourcing)

## Context (from discovery)

- Artifact type: SaaS app and operational dashboard (multi-tenant staff-augmentation operations CRM + isolated Client Portal)
- Positioning: Utilitarian, precision operational ledger
- Audience: Internal staffing operations teams (owners, account managers, sales, recruiters, finance, support) and client stakeholders (client admins, client finance) | Primary action: Track, approve, bill, and resolve placed-staff operations with zero ambiguity between internal ops and client portal sessions
- Adjectives: Accountable, Calm, Legible, Maritime, Structured
- Visual word translations:
  - Accountable -> Every status pairs a geometric marker and explicit label with its semantic hue; financial figures and SLA clocks align right in tabular numerals
  - Calm -> Warm stone-slate neutral canvas (60%) and clean surface steps keep dense multi-panel ledgers scannable without visual noise
  - Legible -> Self-hosted Archivo display headings paired with IBM Plex Sans operational prose and IBM Plex Mono ledger figures at WCAG 2.2 AA contrast in both themes
  - Maritime -> Deep Pine Teal (H=172) operations primary and Slate Cerulean (H=222) client portal boundary anchored on coastal slate neutrals (H=240)
  - Structured -> Strict 2-radius discipline (4px and 8px), 1px hairline borders on flat surfaces, and unmistakable top-bar + sidebar mode framing between Operations and Client Portal
- Aesthetic essence (3 words): Maritime, operational, ledger
- Single-minded proposition: A calm, high-accountability operations ledger where internal teams and client portal users immediately know where they are, what is healthy, and what demands action.
- Archetype: Sage / Operator
- References: admire Linear (quiet structural precision and keyboard discipline), Stripe Dashboard (ledger-grade numeric tables and semantic state clarity), maritime shipping manifests (crisp tabular columns and clear section dividers); avoid generic indigo-purple AI SaaS templates and heavy card-in-card shadow stacks
- Mode: Both (light operational default + designed near-black dark mode with synchronous pre-paint initialization) | Density: Dense (operational dashboard and tabular workflows)
- Constraints: React 19, Vite, Tailwind CSS v4, React Aria Components, TanStack Router/Query; 100% self-hosted fonts; WCAG 2.2 AA in both themes; zero C# API contract changes (`openapi.json` / `schema.d.ts` immutable)

## Aesthetic

- Direction: Staff Augmentation Operations & Client Portal (coastal stone-slate operational ledger selected over Generic Blue SaaS and High-Contrast Editorial Print strictly against Accountable, Calm, Maritime, and Structured adjectives)
- Defining trait: Dual-workspace semantic framing: internal Operations uses Deep Pine Teal (H=172) while Client Portal sessions switch the top boundary rail, mode badge, active navigation, and focus ring to Slate Cerulean (H=222) paired with explicit text labels so workspace context is never ambiguous.
- Signature move: The Workspace Boundary Rail: a 3px full-width top semantic strip (`--color-accent` in Operations, `--color-info` in Client Portal) paired with a labeled mode badge in the sidebar header (`Operations` vs `Client Portal`) and geometric status markers inside every `Badge`.

## Typography

- Display: Archivo (`@fontsource-variable/archivo`) | source: Fontsource (Google Fonts) | license: OFL-1.1
- Body: IBM Plex Sans (`@fontsource/ibm-plex-sans`, weights 400, 500, 600) | source: Fontsource (IBM) | license: OFL-1.1
- Mono: IBM Plex Mono (`@fontsource/ibm-plex-mono`, weights 400, 500) | source: Fontsource (IBM) | license: OFL-1.1
- Scale: deliberate dense operational ratio (~1.14 functional dashboard steps), base 14px body (`0.875rem`) for dense tables and forms, 16px (`1rem`) for sub-headings and emphasized descriptions

| step | token | size | line-height | tracking | use |
| --- | --- | --- | --- | --- | --- |
| kpi | `--text-2xl` | 26px (`1.625rem`) | 1.15 | -0.02em | Dashboard KPI figures (`tabular-nums`) |
| h1 | `--text-xl` | 22px (`1.375rem`) | 1.25 | -0.015em | Page titles (`font-display`) |
| h2 | `--text-lg` | 18px (`1.125rem`) | 1.35 | -0.01em | Dialog titles and primary section headers (`font-display`) |
| base | `--text-base` | 16px (`1rem`) | 1.55 | 0 | Card/group headings (`Demo accounts`, lead copy) |
| body | `--text-sm` | 14px (`0.875rem`) | 1.5 | 0 | Primary UI copy, table rows, buttons, inputs |
| small | `--text-xs` | 12px (`0.75rem`) | 1.4 | 0 | Metadata, badges, helper text, table headers |
| label | `--text-label` | 11px (`0.6875rem`) | 1.35 | 0.02em | Bar chart month ticks and compact micro-labels (absolute floor) |

- Weights: 400 (body/mono), 500 (interactive labels, links, active nav), 600 (headings, KPIs, table headers). Font weight remains constant on hover to prevent layout shift.
- Measure: 65-75ch on prose descriptions, request thread messages, and form helper text.
- Numeric discipline: `font-variant-numeric: tabular-nums` on all currency values, hours, invoice numbers, percentages, and SLA clocks; `.font-mono` applied to invoice numbers, contract references, and SLA elapsed counters.

## Color

- Strategy: Strategic departure from the generic indigo/violet AI default (strictly outside OKLCH H=250-320). Uses coastal stone-slate neutrals (H=240, very low chroma) paired with Deep Pine Teal (H=172) for internal Operations actions and Slate Cerulean (H=222) for informational pipeline/recruitment states and the Client Portal workspace boundary.
- Distribution: 60% stone-slate neutral canvas and surfaces / 30% structural ink, borders, and semantic status indicators / 10% Deep Pine Teal (Operations) or Slate Cerulean (Portal) interactive accents.
- Palette (Light mode, operational default: role -> OKLCH | hex):
  - `canvas` (page bg): `oklch(0.982 0.004 240)` | `#f7f9fc`
  - `surface` (cards, sidebar, header, inputs): `oklch(0.996 0.002 240)` | `#fdfeff`
  - `subtle` (table header, hover rows, neutral badges): `oklch(0.956 0.006 240)` | `#edf1f4`
  - `track` (meter & progress bar tracks, >= 1.6:1 on surface): `oklch(0.835 0.010 240)` | `#c3cacf`
  - `line` (1px hairline dividers): `oklch(0.892 0.009 240)` | `#d6dce1`
  - `line-strong` (input/button borders, >= 3:1 UI boundary): `oklch(0.630 0.014 240)` | `#828a91`
  - `ink` (primary foreground): `oklch(0.220 0.015 240)` | `#141c21`
  - `muted` (secondary foreground): `oklch(0.450 0.015 240)` | `#4e575d`
  - `accent` (Operations primary, Deep Pine Teal H=172): `oklch(0.450 0.085 172)` | `#076450`
  - `accent-hover`: `oklch(0.390 0.074 172)` | `#045240`
  - `accent-ink`: `oklch(0.990 0.004 172)` | `#f9fdfb`
  - `accent-soft`: `oklch(0.940 0.025 172)` | `#dbf1e9`
  - `ok` (Healthy / Approved / Paid / Active / SLA met, Emerald H=150): `oklch(0.460 0.125 150)` | `#046a2f`
  - `ok-soft`: `oklch(0.940 0.035 150)` | `#dcf2df`
  - `warn` (Attention / Pending / At-Risk / Renewals due, Ochre H=72): `oklch(0.490 0.104 72)` | `#845502`
  - `warn-soft`: `oklch(0.950 0.045 80)` | `#ffeccd`
  - `danger` (Critical / Overdue / Breached / Destructive, Crimson H=25): `oklch(0.490 0.175 25)` | `#ae2228`
  - `danger-ink`: `oklch(0.990 0.004 25)` | `#fefbfa`
  - `danger-soft`: `oklch(0.945 0.027 25)` | `#ffe6e4`
  - `info` (Pipeline / Recruitment / Client Portal boundary, Slate Cerulean H=222): `oklch(0.460 0.084 222)` | `#036279`
  - `info-secondary` (Portal secondary share segment, >= 3.5:1 on surface): `oklch(0.615 0.075 222)` | `#4d8fa5`
  - `info-ink`: `oklch(0.990 0.004 222)` | `#f9fcfe`
  - `info-soft`: `oklch(0.940 0.026 222)` | `#d9f0f8`
  - `stage-lead` (Pipeline Lead stage, Cool Medium Slate H=262, >= 3.41:1 on subtle/surface): `oklch(0.605 0.042 262)` | `#74829b`
  - `stage-qualified` (Pipeline Qualified stage, Deep Royal Cerulean H=246, >= 5.35:1 on subtle/surface): `oklch(0.495 0.130 246)` | `#0066a6`
  - `stage-proposal` (Pipeline Proposal stage, Warm Golden Ochre H=68, >= 3.24:1 on subtle/surface): `oklch(0.625 0.150 68)` | `#c17200`
  - `stage-negotiation` (Pipeline Negotiation stage, Deep Pine Teal H=172, >= 8.86:1 on subtle/surface): `oklch(0.365 0.082 172)` | `#004c39`
  - `chart-bar` (Prior-month bar chart fill, >= 3.7:1 on surface): `oklch(0.600 0.064 172)` | `#578d7c`
  - `focus`: `oklch(0.450 0.085 172)` | `#076450` (switches to `--color-info` in `[data-shell="portal"]`)
  - `scrim`: `oklch(0.140 0.010 240 / 0.45)` | `rgba(6, 10, 13, 0.45)`
- Dark mode overrides (`[data-theme="dark"]`):
  - `canvas`: `oklch(0.165 0.010 240)` | `#0a0f12`
  - `surface`: `oklch(0.205 0.012 240)` | `#12181c`
  - `subtle`: `oklch(0.245 0.012 240)` | `#1b2126`
  - `track`: `oklch(0.365 0.014 240)` | `#384045`
  - `line`: `oklch(0.310 0.013 240)` | `#2b3136`
  - `line-strong`: `oklch(0.530 0.015 240)` | `#646d74`
  - `ink`: `oklch(0.935 0.006 240)` | `#e6eaed`
  - `muted`: `oklch(0.720 0.010 240)` | `#9fa6aa`
  - `accent`: `oklch(0.720 0.110 172)` | `#4ebb9d`
  - `accent-hover`: `oklch(0.770 0.105 172)` | `#65caad`
  - `accent-ink`: `oklch(0.160 0.025 175)` | `#02110d`
  - `accent-soft`: `oklch(0.260 0.042 172)` | `#092b22`
  - `ok`: `oklch(0.750 0.120 150)` | `#73c385`
  - `ok-soft`: `oklch(0.260 0.045 150)` | `#122a18`
  - `warn`: `oklch(0.790 0.125 78)` | `#e6b055`
  - `warn-soft`: `oklch(0.270 0.045 72)` | `#34230b`
  - `danger`: `oklch(0.710 0.145 25)` | `#ee7a73`
  - `danger-ink`: `oklch(0.160 0.025 25)` | `#170908`
  - `danger-soft`: `oklch(0.270 0.055 25)` | `#3d1b18`
  - `info`: `oklch(0.730 0.105 222)` | `#50b6d7`
  - `info-secondary`: `oklch(0.545 0.078 222)` | `#347a91`
  - `info-ink`: `oklch(0.160 0.025 222)` | `#021015`
  - `info-soft`: `oklch(0.260 0.044 222)` | `#042933`
  - `stage-lead`: `oklch(0.545 0.040 262)` | `#637188`
  - `stage-qualified`: `oklch(0.715 0.128 244)` | `#54abed`
  - `stage-proposal`: `oklch(0.845 0.145 84)` | `#f9c34d`
  - `stage-negotiation`: `oklch(0.585 0.105 172)` | `#209075`
  - `chart-bar`: `oklch(0.555 0.078 172)` | `#3c826e`
  - `focus`: `oklch(0.720 0.110 172)` | `#4ebb9d`
  - `scrim`: `oklch(0.080 0.010 240 / 0.65)` | `rgba(1, 2, 3, 0.65)`

## Spacing, radius, shadow

- Spacing base: 4px (`0.25rem`), scale: 4, 8, 12, 16, 20, 24, 32px
- Radius: strictly 2 structural values (`--radius-sm: 4px` for badges, menu items, segmented buttons, checkboxes; `--radius-md: 8px` mapped to `rounded-md` and `rounded-lg` for cards, panels, tables, inputs, buttons, and overlays). `rounded-full` is reserved for circular controls and marks: radio indicators, status dots, avatars, the icon-only theme toggle, pills (workspace mode, trend, count and action pills) and progress/meter tracks.
- Shadow approach: Single border-only elevation grammar on all resting surfaces (dashboard panels, KPI tiles, tables, metric strips, pipeline deal cards, portal cards, sign-in cards): flat `bg-surface` over `bg-canvas` framed by crisp 1px `border-line` in both light and dark modes, with zero resting card `box-shadow` so borders and diffuse drop shadows never stack. Floating overlays (modals, popovers, mobile drawer, chart tooltips) use soft shadow elevation (`--shadow-overlay` / `--shadow-popover`) paired with `border: 1px solid transparent` so `@media (forced-colors: active)` preserves crisp edges without stacking visible borders and diffuse shadows.

## Layout and composition

- Grid: Fixed 256px (`w-64`) left navigation rail whose outer `<aside>` stretches the full document height (`md:self-stretch` with `bg-surface` and `border-r-line`) around a sticky viewport-height inner nav wrapper (`md:sticky md:top-0 md:h-dvh`), so full-page captures never clip the sidebar + fluid main ledger workspace (`flex-1 min-w-0`, content capped at `max-w-7xl`). Home: a 4-up executive KPI strip (`grid-cols-2 lg:grid-cols-4`, stacking `TrendPill` below the figure on `<sm` and pairing share/stage bars with inline `12px` legends), then a 2-column dashboard grid on `xl` whose panels show complementary 2×2 operational metrics without repeating top KPIs. 4-column stage board on `xl` with `items-start` columns that size to their deal cards and per-deal metadata cards. List pages lead with `items-start` `PageHeader` alignment and a compact 3-up `MetricStrip` pairing value and hint on one baseline.
- Spacing rhythm: Tight within groups (4-8px between label/input and table cells, 12px between metric tiles), generous between sections (20-24px card padding and inter-panel gaps).
- Signature layout move: The 3px Workspace Boundary Rail across the top of both the sticky sidebar and the sticky top bar, paired with the sidebar brand lockup (emblem tile + single-line `Outsource CRM` wordmark), the workspace mode pill (`Operations` in Deep Pine Teal vs `Client Portal` in Slate Cerulean), immediately anchoring tenant and portal context on every route.
- Density: Dense operational dashboard | Scanning: F-pattern across navigation, page headers, and left-to-right ledger tables with right-aligned figures.
- Responsive: Mobile-first (`md` at 768px reveals persistent sidebar; narrow viewports show a `>=44px` menu trigger plus compact brand mark, `Outsource CRM` wordmark, and workspace/short tenant label in the top bar, scrim backdrop, Escape-key close, and `overscroll-behavior: contain` drawer).

## Components and states

- Button hierarchy: Primary filled (`bg-accent text-accent-ink`), Secondary outlined (`bg-surface border-line-strong`), Quiet text (`bg-transparent hover:bg-subtle`), Danger filled (`bg-danger text-danger-ink`). All bordered interactive controls (buttons, inputs, `SegmentedControl`, `ThemeToggle`, `PanelLink` section CTAs, `DemoAccounts` quick-login rows, mobile menu triggers) use `border-line-strong` (`>= 3.3:1` in both themes). `SegmentedControl` renders the selected segment in solid `bg-accent text-accent-ink font-semibold` (`>= 6.9:1`). All interactive controls define rest, hover, active/pressed, focus-visible, and disabled states.
- Inputs: Always paired with visible `<Label>` elements above the control (never placeholder-as-label), inline `<FieldError>` below, `data-[invalid]:border-danger`, and `data-[focused]` ring without removing native keyboard accessibility.
- Tables: Semantic HTML `<table>`/`<thead>`/`<tbody>`/`<th scope="col">`, 11px uppercase headers (with optional `aria-sort` sortable headers), `py-3` rows, text columns left-aligned, numeric columns right-aligned with `tabular-nums`, single-line `whitespace-nowrap` metadata cells with compact dates (`3 Nov` with full date tooltip) where density requires it, light 1px row separators (`border-line`), `aria-live="polite"` result announcements, and a `Showing X of Y` footer. Rows with a detail page highlight on hover/focus (`hover:bg-subtle focus-within:bg-subtle/80`), emphasize the primary name link, open on a pointer click anywhere in the row, and show a full-contrast `text-muted` chevron (`>= 7:1` at rest, shifting to `text-accent` on hover); the first-cell link stays the keyboard and screen-reader control. Search fields carry a leading search icon; Clients pairs search with an `All / Active / Prospect` segmented filter.
- Charts: `BarChart` has two variants: `area` (monotone smoothed line over an accent gradient fill, zero-based Y-axis, dashed tick gridlines and a latest-point dot) for levels such as headcount, and `bar` (zero-based columns, prior months in `--color-chart-bar` >= 3.7:1 on surface, latest month emphasised in `--color-accent` with an inline bordered value callout directly above the active bar and an accented active month tick) for amounts per month. Axis ticks and legends stay `>= 12px` (`text-xs`). Both carry a caption, a latest-value readout and a signed trend pill, a `role="img"` summary, an `sr-only` data table, and a `role="slider"` overlay: hover shows a tooltip, and `ArrowLeft`/`ArrowRight`/`Home`/`End` step through months with the value in `aria-valuetext`. Sales stage breakdowns render each stage's full monthly value as a `border-line-strong bg-subtle` outlined track containing the solid stage-colored weighted fill (with explicit weighted and full figures per stage) paired with matching legend swatches.
- SLA clock: every SLA badge sits over an opaque-bordered meter (`bg-track border border-line-strong`, >= 3.4:1 in both themes, solid opaque fill = time used against target, coloured by state) and a mono readout such as `3.4h / 4h · 36m left`; while a request waits on the client the elapsed fill stays 100% solid opaque with a crisp 2px `border-r-2 border-surface` split against the hatched unfilled track (`.sla-paused` using `--color-muted`, >= 4.2:1 against `--color-track` in both themes) and the readout says `paused`. Breached/missed meters where elapsed time exceeds target render a 2px vertical `bg-surface` target-threshold marker inside the bar to show overrun magnitude.
- Badges: 6 semantic tones (`neutral`, `accent`, `info`, `ok`, `warn`, `danger`) with 6 distinct geometric markers (`neutral` hollow ring, `accent` concentric target dot, `info` filled rounded square, `ok` filled circle, `warn` filled triangle, `danger` filled diamond) rendered with `aria-hidden="true"` so meaning never relies on hue alone.
- Overlays: React Aria `ModalOverlay`/`Dialog` and `Popover`/`Menu`/`ListBox` with `overscroll-behavior: contain`, `border border-transparent`, `--shadow-overlay`/`--shadow-popover`, Escape dismissal, focus trapping, and focus restoration.
- Empty / loading / error: Dedicated inline loading copy (`Loading…`), contextual empty states in tables and boards, and `role="alert"` inline `Alert` banners with actionable recovery guidance.
- Focus ring: `:focus-visible { outline: 2px solid var(--color-focus); outline-offset: 2px; }`. React Aria controls and landmarks using `outline-hidden` pair it with `focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus` (and `data-[focus-visible]:outline-solid data-[focus-visible]:outline-2 data-[focus-visible]:outline-offset-2 data-[focus-visible]:outline-focus` on interactive controls) so `--tw-outline-style` resets from `none` to `solid` on keyboard focus while surviving `forced-colors` and `overflow: hidden`.

### Key-Action Map (Custom Interactive Widgets)

| Widget | Keys | Behavior |
| --- | --- | --- |
| Mobile Navigation Drawer | `Enter`/`Space` on Menu button, `Esc`, Close button, click scrim | Opens/closes drawer; moves focus into drawer and marks background column `inert` while open; `Esc`/Close restores focus to Menu trigger |
| `ActionMenu` & `UserMenu` | `Enter`/`Space` to open, `ArrowUp`/`ArrowDown` to navigate, `Enter` to invoke, `Esc` to close | React Aria `MenuTrigger` manages focus into menu and restores focus to trigger on close |
| `Select` | `Enter`/`Space`/`ArrowDown` to open, `ArrowUp`/`ArrowDown` to highlight, `Enter` to select, `Esc` to dismiss | React Aria `Select` traps listbox navigation and restores trigger focus |
| `SegmentedControl` | `Tab` to group, `ArrowLeft`/`ArrowRight` to switch selection, `Space`/`Enter` to confirm | React Aria `ToggleButtonGroup` (`selectionMode="single"`, `disallowEmptySelection`) |
| `BarChart` explorer | `Tab` to focus, `ArrowLeft`/`ArrowRight` (or `Down`/`Up`) to step months, `Home`/`End` for first/last | `role="slider"` overlay; `aria-valuetext` announces month and exact value; blur clears the tooltip |
| `Dialog` / `ConfirmDialog` | `Tab`/`Shift+Tab` trapped inside modal, `Esc` dismisses `dialog` (not `alertdialog` unless Cancel) | React Aria `ModalOverlay` traps focus and restores focus to opening button on close |

## Motion

- Duration scale: `--duration-instant: 80ms`, `--duration-fast: 140ms`, `--duration-normal: 200ms`
- Easing: `--ease-out: cubic-bezier(0.22, 1, 0.36, 1)`
- What animates: Only `opacity` and `transform` (plus discrete color swaps on interactive controls); zero `transition-all`, zero animated `box-shadow`, zero transition on theme switching.
- Reduced motion: `@media (prefers-reduced-motion: reduce)` collapses transform animations to instant or subtle opacity fades and sets scroll behavior to `auto`.

## Iconography

- Set: `src/web/src/components/ui/Icons.tsx`, a zero-dependency Lucide-style set (24-unit viewBox, `strokeWidth="1.75"`, round caps and joins, `currentColor`, `aria-hidden="true"`, 16px by default) used for every navigation item, panel header, metric well, action arrow and chevron; plus `BrandMark` (a ledger page crossed by entry lines) and `Monogram` (initials tile for clients and companies; avatars use initials in a circle). Badge tone markers stay the geometric glyphs above.
- Consistency: Icons are always decorative and sit beside a text label; directional icons respect logical layout. The favicon (`src/web/public/favicon.svg`) is the same mark on a Pine Teal tile, with a `prefers-color-scheme: dark` variant.

## Imagery and illustration

- Mode: Functional typographic and data-visualization ledgers (`BarChart` with semantic bars and screen-reader data table). No stock photography, no gradient blobs, no decorative illustrations or mascots.
- Material slot: Structured operational ledger surfaces combining Archivo display numerals, IBM Plex Mono financial/SLA metadata, and the Workspace Boundary Rail.

## Dark mode

- Base bg: Near-black coastal slate `oklch(0.165 0.010 240)` (`#0a0f12`), never `#000000`.
- Text: Off-white `oklch(0.935 0.006 240)` (`#e6eaed`), never `#ffffff`.
- Elevation ramp: Lightness steps from canvas `0.165` -> surface `0.205` -> subtle `0.245`; borders (`0.310` / `0.530`) are lighter than the surface they frame, with `--color-line-strong` >= 3:1 against dark canvas, surface, and subtle.
- Accents (dark): Lighter, calibrated siblings (`accent L=0.720`, `info L=0.730`, `ok L=0.750`, `warn L=0.790`, `danger L=0.710`) with high-contrast dark ink on solid fills and AA-compliant text on `-soft` fills.
- Flash-free initialization: Synchronous inline pre-paint `<script>` in `index.html` reads `localStorage['outsourcecrm.theme']` (falling back to `prefers-color-scheme: dark`), sets `document.documentElement.dataset.theme`, `document.documentElement.style.colorScheme`, and updates `<meta name="theme-color">` before first paint.

## Accessibility

- Contrast: WCAG 2.2 AA (>= 4.5:1 normal text, >= 3:1 large text and UI boundaries) verified in both light and dark themes.
- Focus: Visible 2px solid `--color-focus` outline with 2px offset across all interactive elements; `scroll-margin-top: 4.5rem` on `h1, h2, h3, [id]` prevents sticky/top bars from obscuring focused anchors.
- Keyboard: Full keyboard operability across navigation, tables, menus, dialogs, selects, and segmented controls; skip-to-content link at top of shell.
- Targets: Mobile menu trigger and Demo Accounts sign-in rows meet `>=44px` height; desktop toolbar and table row buttons meet `>=28px-36px` (`>=24px` WCAG 2.5.8 floor).
- Color independence: Every status badge pairs a geometric marker and text label with color; Operations vs Client Portal workspace boundary uses both color and explicit text badges (`Operations` / `Client Portal`).
- Reduced motion: Honored via `@media (prefers-reduced-motion: reduce)`.

## Tokens (source of truth)

```css
:root {
  --font-display: 'Archivo Variable', 'Archivo', 'IBM Plex Sans', ui-sans-serif, system-ui, sans-serif;
  --font-sans: 'IBM Plex Sans', ui-sans-serif, system-ui, sans-serif;
  --font-mono: 'IBM Plex Mono', ui-monospace, SFMono-Regular, Menlo, monospace;

  --text-label: 0.6875rem;
  --text-label--line-height: 1.35;
  --text-label--letter-spacing: 0.02em;
  --text-xs: 0.75rem;
  --text-xs--line-height: 1.4;
  --text-sm: 0.875rem;
  --text-sm--line-height: 1.5;
  --text-base: 1rem;
  --text-base--line-height: 1.55;
  --text-lg: 1.125rem;
  --text-lg--line-height: 1.35;
  --text-lg--letter-spacing: -0.01em;
  --text-xl: 1.375rem;
  --text-xl--line-height: 1.25;
  --text-xl--letter-spacing: -0.015em;
  --text-2xl: 1.625rem;
  --text-2xl--line-height: 1.15;
  --text-2xl--letter-spacing: -0.02em;

  --radius-sm: 4px;
  --radius-md: 8px;
  --radius-lg: 8px;

  --duration-instant: 80ms;
  --duration-fast: 140ms;
  --duration-normal: 200ms;
  --ease-out: cubic-bezier(0.22, 1, 0.36, 1);

  --color-canvas: oklch(0.982 0.004 240);
  --color-surface: oklch(0.996 0.002 240);
  --color-subtle: oklch(0.956 0.006 240);
  --color-track: oklch(0.835 0.010 240);
  --color-line: oklch(0.892 0.009 240);
  --color-line-strong: oklch(0.630 0.014 240);
  --color-ink: oklch(0.220 0.015 240);
  --color-muted: oklch(0.450 0.015 240);

  --color-accent: oklch(0.450 0.085 172);
  --color-accent-hover: oklch(0.390 0.074 172);
  --color-accent-ink: oklch(0.990 0.004 172);
  --color-accent-soft: oklch(0.940 0.025 172);

  --color-ok: oklch(0.460 0.125 150);
  --color-ok-soft: oklch(0.940 0.035 150);
  --color-warn: oklch(0.490 0.104 72);
  --color-warn-soft: oklch(0.950 0.045 80);
  --color-danger: oklch(0.490 0.175 25);
  --color-danger-ink: oklch(0.990 0.004 25);
  --color-danger-soft: oklch(0.945 0.027 25);
  --color-info: oklch(0.460 0.084 222);
  --color-info-secondary: oklch(0.615 0.075 222);
  --color-info-ink: oklch(0.990 0.004 222);
  --color-info-soft: oklch(0.940 0.026 222);
  --color-stage-lead: oklch(0.605 0.042 262);
  --color-stage-qualified: oklch(0.495 0.130 246);
  --color-stage-proposal: oklch(0.625 0.150 68);
  --color-stage-negotiation: oklch(0.365 0.082 172);
  --color-chart-bar: oklch(0.600 0.064 172);

  --color-focus: oklch(0.450 0.085 172);
  --color-scrim: oklch(0.140 0.010 240 / 0.45);

  --shadow-popover:
    0 0 0 1px oklch(0.220 0.015 240 / 0.08),
    0 4px 12px -2px oklch(0.220 0.015 240 / 0.10);
  --shadow-overlay:
    0 0 0 1px oklch(0.220 0.015 240 / 0.08),
    0 12px 28px -6px oklch(0.220 0.015 240 / 0.16),
    0 2px 6px -1px oklch(0.220 0.015 240 / 0.06);
}

[data-theme='dark'] {
  --color-canvas: oklch(0.165 0.010 240);
  --color-surface: oklch(0.205 0.012 240);
  --color-subtle: oklch(0.245 0.012 240);
  --color-track: oklch(0.365 0.014 240);
  --color-line: oklch(0.310 0.013 240);
  --color-line-strong: oklch(0.530 0.015 240);
  --color-ink: oklch(0.935 0.006 240);
  --color-muted: oklch(0.720 0.010 240);

  --color-accent: oklch(0.720 0.110 172);
  --color-accent-hover: oklch(0.770 0.105 172);
  --color-accent-ink: oklch(0.160 0.025 175);
  --color-accent-soft: oklch(0.260 0.042 172);

  --color-ok: oklch(0.750 0.120 150);
  --color-ok-soft: oklch(0.260 0.045 150);
  --color-warn: oklch(0.790 0.125 78);
  --color-warn-soft: oklch(0.270 0.045 72);
  --color-danger: oklch(0.710 0.145 25);
  --color-danger-ink: oklch(0.160 0.025 25);
  --color-danger-soft: oklch(0.270 0.055 25);
  --color-info: oklch(0.730 0.105 222);
  --color-info-secondary: oklch(0.545 0.078 222);
  --color-info-ink: oklch(0.160 0.025 222);
  --color-info-soft: oklch(0.260 0.044 222);
  --color-stage-lead: oklch(0.545 0.040 262);
  --color-stage-qualified: oklch(0.715 0.128 244);
  --color-stage-proposal: oklch(0.845 0.145 84);
  --color-stage-negotiation: oklch(0.585 0.105 172);
  --color-chart-bar: oklch(0.555 0.078 172);

  --color-focus: oklch(0.720 0.110 172);
  --color-scrim: oklch(0.080 0.010 240 / 0.65);

  --shadow-popover:
    0 0 0 1px oklch(1 0 0 / 0.10),
    0 8px 20px -4px oklch(0 0 0 / 0.48);
  --shadow-overlay:
    0 0 0 1px oklch(1 0 0 / 0.12),
    0 16px 32px -6px oklch(0 0 0 / 0.55);
}

[data-shell='portal'] {
  --color-focus: var(--color-info);
}
```

- Adapter: Tailwind CSS v4 `@theme` inside `src/web/src/styles/app.css`

## Cards and surfaces

- Cards/surfaces: Single border-only elevation grammar (`1px` `border-line` on `bg-surface` with `8px` radius, `16px-24px` padding, zero resting drop shadows in light or dark mode). Urgent portal cards sit in their own `Needs your attention` section (separate from `Account overview`) and use a subtle semantic `border-warn/35` border with a bordered icon badge instead of thick left stripes or tinted fills. Overlays (`Dialog`, `Popover`, mobile drawer) use `--shadow-overlay`/`--shadow-popover` + `border border-transparent` (for `forced-colors`) and `overscroll-behavior: contain`.
- Nesting: Avoid cards-in-cards; inner groupings use hairline dividers (`divide-y divide-line`) or surface shifts (`bg-subtle/50` stage columns containing flat bordered deal items).

## Slop audit

- Date: 2026-12-06 | Result: Pass (0 fired tells after fixes)
- Notes: Caught and resolved prior blue-indigo (`H=255`) default palette, single-family typography, 10 `outline-none` focus removals (`ui_lint.py` High=0 Medium=0 Low=0), 1 arbitrary `text-[11px]` bracket override (`check_tokens.py` exit 0 across 162 files), `DealCard` hairline-border + drop-shadow stacking, raw `text-white`/`bg-black/40` literals, missing dark-mode pre-paint initialization, and missing non-color workspace/status markers. Live browser pixel rendering and runtime computed contrast remain unverified in headless source checks.

## Changelog

- 2026-12-06: Established coastal stone-slate ledger design system in `DESIGN.md`, replacing generic blue (`H=255`) defaults with Deep Pine Teal (`H=172`) operations accent, Slate Cerulean (`H=222`) portal/pipeline semantics, self-hosted Archivo + IBM Plex Sans + IBM Plex Mono typography, flash-free dark mode initialization, and WCAG 2.2 AA craft fixes.
- 2026-12-06: 9.5/10 UI/UX overhaul. Added `--shadow-card` (deliberately reversing the earlier zero-card-shadow rule, kept below 8% alpha), the `Icons.tsx` set, `BrandMark`/`Monogram`, and an SVG favicon (fixing the `/favicon.ico` 404). Fixed the sidebar height cutoff (`min-h-dvh` shell, sticky `h-dvh` sidebar) and the active-rail corner clipping (rail now a `::before` bar). Rebuilt Home as an executive bento (KPI strip with trend pills and sparklines, 2×2 figure grids, area and column chart variants, weighted pipeline-by-stage breakdown), the portal home as greeting band + attention cards + account summary, and sign-in as a split layout with per-account Operations/Client Portal badges (fixing a group-level badge mislabel). Added the visual SLA meter, the pipeline stage funnel and enriched deal cards, and `MetricStrip` + table footers on Clients and Requests.
- 2026-12-06: Flagship polish pass. Rebranded sign-in subtitle to "Staff Augmentation Operations & Client Portal", removed decorative double wrapper frames, added top-right `ThemeToggle`, realistic input placeholders, and balanced two-column sign-in/demo heights. Eliminated Home KPI duplication across Workforce, Finance, and Sales panels, added inline legends on KPI share/stage bars, switched Sales legend to theme-agnostic swatches, anchored `BarChart` area Y-axis at `0` without a floating peak line, and standardized `formatMoneyCompact` (`$10.0k`) and `/mo` suffixes. Stretched desktop sidebar full document height (`md:self-stretch` + sticky inner nav), added compact brand/workspace/tenant header on mobile, and aligned mobile KPI `TrendPill` stacking. Tightened Requests single-line metadata with compact dates and `items-start` `PageHeader` actions, split Portal Home into `Needs your attention` vs `Account overview` with subtle `border-warn/35` framing and labeled Account summary split bars (separating requests from billing), replaced repeated Pipeline stage bars with per-deal metadata (kind pill, seats/role, owner, close date), and added `All / Active / Prospect` filtering and sortable column headers on Clients.
- 2026-12-07: v6 WCAG 1.4.11 & visual craft pass. Added calibrated `--color-track`, `--color-chart-bar`, `--color-info-secondary`, and `--color-stage-lead` tokens in both themes (`>= 3.5:1` graphical contrast), switched `SegmentedControl` selected state to solid `bg-accent text-accent-ink font-semibold`, upgraded bordered interactive controls (`PanelLink`, `ThemeToggle`, mobile menu buttons) to `border-line-strong` (`>= 3.3:1`), rebuilt `Pipeline by stage` with outlined full-value tracks (`border-line-strong bg-subtle`) + solid stage-colored weighted fills + explicit full figures + accurate legend swatches, removed `--shadow-card` for a single border-only resting card elevation grammar, raised clickable table row chevrons to full `text-muted` contrast with group-hover affordances, added bordered `bg-track` SLA meter tracks, separated Portal `Team & placements` share segments with a `2px` card-background gap and `bg-info-secondary`, compacted `MetricStrip`, set `items-start` on the Pipeline Kanban board, balanced Sign-in left/right column alignment with unambiguous empty-state placeholders, and raised Home chart/legend micro-labels to `12px` (`text-xs`).
- 2026-12-07: v7 WCAG 1.4.11 & craft polish pass. Upgraded `ShareBar` and `SlaMeter` track outlines plus clickable `DemoAccounts` quick-login button borders/dividers to opaque `border-line-strong` (`>= 3.4:1` in both themes) and strengthened `.sla-paused` diagonal hatching to `var(--color-muted)` (`>= 4.2:1` against `--color-track` in both themes); bumped `/mo` suffixes on Weighted forecast and Pipeline deal cards to `font-medium text-muted` (`> 7:1` stroke contrast); added a resting inline bordered accent value label directly above the active column bar plus accented active month tick on `BarChart`; switched Sign-in columns to `lg:items-start` with natural `mt-4` Demo accounts footnote spacing; locked the Weighted forecast stage legend to a clean 2×2 grid on mobile, standardized 2-line mobile stage value stacking across all `Pipeline by stage` rows, and added consistent `border-line` hairlines to neutral Home `Figure` sub-tiles; widened Portal `Split` stacked bar segment gaps to `gap-1` (`4px`).
- 2026-12-07: v8 final surgical polish pass. Kept paused `SlaMeter` elapsed fills 100% solid opaque with a `border-r-2 border-surface` split against `.sla-paused` hatching and added a 2px vertical `bg-surface` target-threshold marker on breached/missed meters when elapsed exceeds target; introduced dedicated calibrated 4-stage pipeline tokens (`--color-stage-lead`, `--color-stage-qualified`, `--color-stage-proposal`, `--color-stage-negotiation`) across light and dark themes (`>= 1.54:1` pairwise luminance separation + deuteranopia distinction) and upgraded the Weighted forecast KPI legend to directly pair each stage swatch with its weighted value; moved Sign-in `Operations`/`Client Portal` badges to tenant group headers and restored balanced `lg:items-stretch` two-column height parity with aligned bottom footers; standardized typographic ellipsis (`…`) on search and password placeholders and widened Portal `AttentionCard` figure-to-label spacing with `inline-flex flex-wrap items-baseline gap-x-2`.
