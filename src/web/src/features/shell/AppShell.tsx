import { Link, type LinkProps } from '@tanstack/react-router'
import { useEffect, useRef, useState, type ReactNode } from 'react'
import { Badge } from '@/components/ui/Badge'
import { useMe } from '@/features/auth/session'
import { ThemeToggle } from './ThemeToggle'
import { UserMenu } from './UserMenu'

export interface NavItem {
  label: string
  to: LinkProps['to']
  /** Shown only to users holding this permission; omit for items everyone in the layout can use. */
  permission?: string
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

  const visible = sections
    .map((section) => ({ ...section, items: section.items.filter((i) => !i.permission || me.permissions.includes(i.permission)) }))
    .filter((section) => section.items.length > 0)

  const workspaceLabel = isPortal ? 'Client Portal' : 'Operations'
  const workspaceTone = isPortal ? 'info' : 'accent'
  const activeNavClass = isPortal ? 'bg-info-soft text-info nav-active-rail' : 'bg-accent-soft text-accent nav-active-rail'

  return (
    <div
      data-shell={resolvedMode}
      className={['workspace-rail flex min-h-screen', isPortal ? 'border-info' : 'border-accent'].join(' ')}
    >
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
          'w-60 shrink-0 flex-col overscroll-contain bg-surface focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus md:static md:flex md:border-r md:border-line md:shadow-none',
          menuOpen ? 'fixed inset-y-0 left-0 z-30 flex border-r border-transparent shadow-overlay' : 'hidden',
        ].join(' ')}
      >
        <div className="border-b border-line px-5 py-4">
          <div className="flex items-center justify-between gap-2">
            <p className="text-xs font-semibold tracking-wide text-muted uppercase">Outsource CRM</p>
            <div className="flex items-center gap-1.5">
              <Badge tone={workspaceTone}>{workspaceLabel}</Badge>
              <button
                type="button"
                aria-label="Close navigation menu"
                onClick={() => closeMenu(true)}
                className="inline-flex h-7 items-center justify-center rounded-sm border border-line-strong px-2 text-xs font-medium text-ink hover:bg-subtle focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus md:hidden"
              >
                Close
              </button>
            </div>
          </div>
          {/* Portal users see their own company first; the outsourcing company is who runs the portal. */}
          <p className="mt-2 truncate font-display text-sm font-semibold text-ink">{me.client?.name ?? me.company.name}</p>
          {me.client && <p className="truncate text-xs text-muted">with {me.company.name}</p>}
        </div>
        <nav aria-label={navLabel} className="flex-1 overflow-y-auto overscroll-contain px-3 py-4">
          {visible.map((section, index) => (
            <div key={section.title ?? index} className="mb-5">
              {section.title && (
                <p className="mb-1.5 px-2 text-xs font-semibold tracking-wide text-muted uppercase">{section.title}</p>
              )}
              <ul className="flex flex-col gap-0.5">
                {section.items.map((item) => (
                  <li key={item.label}>
                    <Link
                      to={item.to}
                      activeOptions={{ exact: item.to === '/' || item.to === '/portal' }}
                      onClick={() => closeMenu(false)}
                      className="block rounded-md px-2.5 py-1.5 text-sm font-medium"
                      inactiveProps={{ className: 'text-ink hover:bg-subtle' }}
                      activeProps={{ className: activeNavClass, 'aria-current': 'page' }}
                    >
                      {item.label}
                    </Link>
                  </li>
                ))}
              </ul>
            </div>
          ))}
        </nav>
      </aside>
      <div className="flex min-w-0 flex-1 flex-col" inert={menuOpen}>
        <header className="flex h-14 items-center gap-2 border-b border-line bg-surface px-4 md:justify-end md:px-6">
          <div className="mr-auto flex items-center gap-2 md:hidden">
            <button
              ref={menuButtonRef}
              type="button"
              aria-expanded={menuOpen}
              aria-controls="app-menu"
              onClick={() => setMenuOpen((open) => !open)}
              className="inline-flex min-h-11 min-w-11 items-center justify-center rounded-md border border-line-strong px-3 text-sm font-medium text-ink hover:bg-subtle focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus"
            >
              {menuOpen ? 'Close menu' : 'Menu'}
            </button>
            <Badge tone={workspaceTone}>{workspaceLabel}</Badge>
          </div>
          <ThemeToggle />
          <UserMenu />
        </header>
        <main
          id="main"
          tabIndex={-1}
          className="flex-1 px-4 py-6 focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus md:px-8"
        >
          {children}
        </main>
      </div>
    </div>
  )
}
