import { Link, useRouterState, type LinkProps } from '@tanstack/react-router'
import { useEffect, useRef, useState, type ReactNode } from 'react'
import { BrandMark, Icon, type IconName } from '@/components/ui/Icons'
import { useMe } from '@/features/auth/session'
import { ThemeToggle } from './ThemeToggle'
import { UserMenu } from './UserMenu'

export interface NavItem {
  label: string
  to: LinkProps['to']
  /** Shown only to users holding this permission; omit for items everyone in the layout can use. */
  permission?: string
  /** A 16px glyph shown before the label; decorative, the label carries the meaning. */
  icon?: IconName
}

export interface NavSection {
  title?: string
  items: NavItem[]
}

export type ShellMode = 'operations' | 'portal'

/** The signed-in frame: a sidebar of the areas this user may use, and a top bar with their menu. */
export function AppShell({
  navLabel,
  sections,
  mode,
  children,
}: {
  navLabel: string
  sections: NavSection[]
  mode?: ShellMode
  children: ReactNode
}) {
  const me = useMe()
  const resolvedMode: ShellMode = mode ?? (me.kind === 'Portal' ? 'portal' : 'operations')
  const isPortal = resolvedMode === 'portal'
  // On narrow screens the sidebar is a panel opened from the top bar; from md up it is always shown.
  const [menuOpen, setMenuOpen] = useState(false)
  const menuButtonRef = useRef<HTMLButtonElement>(null)
  const asideRef = useRef<HTMLElement>(null)
  const restoreFocusRef = useRef(false)
  const focusMainRef = useRef(false)

  const closeMenu = (restoreFocus = false) => {
    if (menuOpen && !restoreFocus) focusMainRef.current = true
    restoreFocusRef.current = restoreFocus
    setMenuOpen(false)
  }

  useEffect(() => {
    if (menuOpen) {
      const firstFocusable = asideRef.current?.querySelector<HTMLElement>('a[href], button:not([disabled])')
      ;(firstFocusable ?? asideRef.current)?.focus()
    } else if (restoreFocusRef.current) {
      restoreFocusRef.current = false
      menuButtonRef.current?.focus()
    } else if (focusMainRef.current) {
      focusMainRef.current = false
      document.getElementById('main')?.focus()
    }
  }, [menuOpen])

  useEffect(() => {
    if (!menuOpen) return
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault()
        restoreFocusRef.current = true
        setMenuOpen(false)
      }
    }
    const desktopQuery = window.matchMedia?.('(min-width: 768px)')
    const onDesktopChange = (event: MediaQueryListEvent) => {
      if (event.matches) setMenuOpen(false)
    }
    window.addEventListener('keydown', onKeyDown)
    desktopQuery?.addEventListener?.('change', onDesktopChange)
    return () => {
      window.removeEventListener('keydown', onKeyDown)
      desktopQuery?.removeEventListener?.('change', onDesktopChange)
    }
  }, [menuOpen])


  const pathname = useRouterState({ select: (state) => state.location.pathname })

  const visible = sections
    .map((section) => ({ ...section, items: section.items.filter((i) => !i.permission || me.permissions.includes(i.permission)) }))
    .filter((section) => section.items.length > 0)

  const workspaceLabel = isPortal ? 'Client Portal' : 'Operations'
  const activeNavClass = isPortal ? 'bg-info-soft text-info nav-active-rail' : 'bg-accent-soft text-accent nav-active-rail'
  const tone = isPortal
    ? { tile: 'bg-info text-info-ink', pill: 'bg-info-soft text-info border-info/25', rail: 'border-t-info', dot: 'bg-info' }
    : { tile: 'bg-accent text-accent-ink', pill: 'bg-accent-soft text-accent border-accent/25', rail: 'border-t-accent', dot: 'bg-accent' }
  const current = currentLocation(visible, pathname)

  const workspacePill = (
    <span
      className={`inline-flex items-center gap-1.5 rounded-full border px-2 py-0.5 text-label font-semibold tracking-wider whitespace-nowrap uppercase ${tone.pill}`}
    >
      <span aria-hidden="true" className={`data-mark size-1.5 rounded-full ${tone.dot}`} />
      {workspaceLabel}
    </span>
  )

  const tenantName = me.client?.name ?? me.company.name

  return (
    <div data-shell={resolvedMode} className="flex min-h-dvh items-stretch">
      <a
        href="#main"
        className="sr-only focus:not-sr-only focus:absolute focus:top-2 focus:left-2 focus:z-40 focus:rounded-md focus:border focus:border-line-strong focus:bg-surface focus:px-3 focus:py-2 focus:text-sm focus:font-medium focus:text-ink focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus"
      >
        Skip to content
      </a>
      {menuOpen && (
        <button
          type="button"
          tabIndex={-1}
          aria-label="Close navigation menu"
          onClick={() => closeMenu(true)}
          className="fixed inset-0 z-20 bg-scrim md:hidden"
        />
      )}
      <aside
        ref={asideRef}
        id="app-menu"
        tabIndex={-1}
        className={[
          'w-64 shrink-0 flex-col bg-surface focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-focus',
          'md:flex md:self-stretch md:border-r md:border-r-line md:shadow-none',
          menuOpen ? 'fixed inset-y-0 left-0 z-30 flex overscroll-contain shadow-overlay' : 'hidden',
        ].join(' ')}
      >
        <div className={`workspace-rail flex h-full flex-col md:sticky md:top-0 md:h-dvh md:overscroll-contain ${tone.rail}`}>
          <div className="px-4 pt-4 pb-3">
            <div className="flex items-center gap-2.5">
              <span className={`inline-flex size-9 shrink-0 items-center justify-center rounded-md ${tone.tile}`}>
                <BrandMark className="size-5" />
              </span>
              <div className="min-w-0 flex-1">
                <p className="font-display text-sm leading-tight font-semibold tracking-tight whitespace-nowrap text-ink">Outsource CRM</p>
                <div className="mt-1">{workspacePill}</div>
              </div>
              <button
                type="button"
                aria-label="Close navigation menu"
                onClick={() => closeMenu(true)}
                className="inline-flex size-9 items-center justify-center rounded-md border border-line-strong text-muted hover:bg-subtle hover:text-ink focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus md:hidden"
              >
                <Icon name="close" />
              </button>
            </div>
            {/* Portal users see their own company first; the outsourcing company is who runs the portal. */}
            <div className="mt-4 rounded-md border border-line bg-subtle/60 px-3 py-2.5">
              <p className="text-label font-semibold tracking-wider text-muted uppercase">{isPortal ? 'Client account' : 'Tenant'}</p>
              <p className="mt-0.5 truncate text-sm font-semibold text-ink">{tenantName}</p>
              {me.client && <p className="truncate text-xs text-muted">with {me.company.name}</p>}
            </div>
          </div>
          <nav aria-label={navLabel} className="flex-1 overflow-y-auto overscroll-contain border-t border-line px-3 pt-3 pb-5">
            {visible.map((section, index) => (
              <div key={section.title ?? index} className={index > 0 ? 'mt-5' : ''}>
                {section.title && <p className="mb-1.5 px-2.5 text-label font-semibold tracking-wider text-muted uppercase">{section.title}</p>}
                <ul className="flex flex-col gap-0.5">
                  {section.items.map((item) => (
                    <li key={item.label}>
                      <Link
                        to={item.to}
                        activeOptions={{ exact: item.to === '/' || item.to === '/portal' }}
                        onClick={() => closeMenu(false)}
                        className="flex items-center gap-2.5 rounded-md px-2.5 py-1.5 text-sm font-medium transition-colors"
                        inactiveProps={{ className: 'text-ink hover:bg-subtle [&_svg]:text-muted hover:[&_svg]:text-ink' }}
                        activeProps={{ className: activeNavClass, 'aria-current': 'page' }}
                      >
                        {item.icon && <Icon name={item.icon} />}
                        <span className="truncate">{item.label}</span>
                      </Link>
                    </li>
                  ))}
                </ul>
              </div>
            ))}
          </nav>
        </div>
      </aside>
      <div className="flex min-w-0 flex-1 flex-col" inert={menuOpen}>
        <header
          className={`workspace-rail sticky top-0 z-10 flex h-14 items-center gap-2 border-b border-b-line bg-surface/95 px-4 backdrop-blur-sm md:px-6 ${tone.rail}`}
        >
          <div className="mr-auto flex min-w-0 items-center gap-2.5 md:hidden">
            <button
              ref={menuButtonRef}
              type="button"
              aria-label="Menu"
              aria-expanded={menuOpen}
              aria-controls="app-menu"
              onClick={() => setMenuOpen((open) => !open)}
              className="inline-flex size-11 shrink-0 items-center justify-center rounded-md border border-line-strong text-ink hover:bg-subtle focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus"
            >
              <Icon name="menu" className="size-5" />
            </button>
            <span className={`inline-flex size-7 shrink-0 items-center justify-center rounded-md ${tone.tile}`}>
              <BrandMark className="size-4" />
            </span>
            <div className="min-w-0">
              <p className="truncate font-display text-xs leading-tight font-semibold tracking-tight text-ink">Outsource CRM</p>
              <p title={tenantName} className="flex items-center gap-1 truncate text-label leading-tight text-muted">
                <span aria-hidden="true" className={`data-mark size-1.5 shrink-0 rounded-full ${tone.dot}`} />
                <span className="truncate">{`${workspaceLabel} · ${shortTenant(tenantName)}`}</span>
              </p>
            </div>
          </div>
          <p className="mr-auto hidden min-w-0 items-center gap-1.5 text-sm md:flex">
            <span className="truncate text-muted">{current.section ?? workspaceLabel}</span>
            <Icon name="chevronRight" className="size-3.5 text-muted" />
            <span className="truncate font-medium text-ink">{current.label ?? 'Overview'}</span>
          </p>
          <ThemeToggle />
          <span aria-hidden="true" className="mx-1 hidden h-6 w-px bg-line sm:block" />
          <UserMenu />
        </header>
        <main
          id="main"
          tabIndex={-1}
          className="flex-1 px-4 py-6 focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-focus md:px-8 md:py-8"
        >
          <div className="mx-auto w-full max-w-7xl">{children}</div>
        </main>
      </div>
    </div>
  )
}

/** Compact tenant label for the narrow mobile top bar; the full name stays in the title and sidebar card. */
function shortTenant(name: string) {
  const trimmed = name.replace(/\s+(Outsourcing|Logistics|Partners|Solutions|Services|Group|Inc\.?|Ltd\.?|LLC)$/i, '').trim()
  return trimmed || name
}

/** The nav section and item the address sits under, longest match first, for the top bar's location line. */
function currentLocation(sections: NavSection[], pathname: string): { section?: string; label?: string } {
  let best: { section?: string; label?: string; length: number } = { length: -1 }
  for (const section of sections) {
    for (const item of section.items) {
      const to = typeof item.to === 'string' ? item.to : ''
      const matches = pathname === to || (to !== '/' && to !== '/portal' && pathname.startsWith(`${to}/`))
      if (matches && to.length > best.length) best = { section: section.title, label: item.label, length: to.length }
    }
  }
  return best
}
