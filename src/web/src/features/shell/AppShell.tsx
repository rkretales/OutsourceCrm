import { Link, type LinkProps } from '@tanstack/react-router'
import type { ReactNode } from 'react'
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

/** The signed-in frame: a sidebar of the areas this user may use, and a top bar with their menu. */
export function AppShell({ navLabel, sections, children }: { navLabel: string; sections: NavSection[]; children: ReactNode }) {
  const me = useMe()
  const visible = sections
    .map((section) => ({ ...section, items: section.items.filter((i) => !i.permission || me.permissions.includes(i.permission)) }))
    .filter((section) => section.items.length > 0)

  return (
    <div className="flex min-h-screen">
      <a href="#main" className="sr-only focus:not-sr-only focus:absolute focus:top-2 focus:left-2 focus:z-10 focus:rounded focus:bg-surface focus:px-3 focus:py-2">
        Skip to content
      </a>
      <aside className="flex w-60 shrink-0 flex-col border-r border-line bg-surface">
        <div className="border-b border-line px-5 py-4">
          <p className="text-xs font-semibold tracking-wide text-muted uppercase">Outsource Company CRM</p>
          {/* Portal users see their own company first; the outsourcing company is who runs the portal. */}
          <p className="mt-1 truncate text-sm font-semibold">{me.client?.name ?? me.company.name}</p>
          {me.client && <p className="truncate text-xs text-muted">with {me.company.name}</p>}
        </div>
        <nav aria-label={navLabel} className="flex-1 overflow-y-auto px-3 py-4">
          {visible.map((section, index) => (
            <div key={section.title ?? index} className="mb-5">
              {section.title && <p className="mb-1 px-2 text-xs font-semibold tracking-wide text-muted uppercase">{section.title}</p>}
              <ul>
                {section.items.map((item) => (
                  <li key={item.label}>
                    <Link
                      to={item.to}
                      activeOptions={{ exact: item.to === '/' || item.to === '/portal' }}
                      className="block rounded-md px-2 py-1.5 text-sm text-ink hover:bg-subtle"
                      activeProps={{ className: 'bg-accent-soft font-medium text-accent', 'aria-current': 'page' }}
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
      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex h-14 items-center justify-end gap-2 border-b border-line bg-surface px-6">
          <ThemeToggle />
          <UserMenu />
        </header>
        <main id="main" className="flex-1 px-8 py-6">
          {children}
        </main>
      </div>
    </div>
  )
}
