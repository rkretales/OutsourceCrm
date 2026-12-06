import { useNavigate } from '@tanstack/react-router'
import { Button, Menu, MenuItem, MenuTrigger, Popover } from 'react-aria-components'
import { Icon } from '@/components/ui/Icons'
import { initials } from '@/lib/initials'
import { useMe, useSignOut } from '@/features/auth/session'

export function UserMenu() {
  const me = useMe()
  const signOut = useSignOut()
  const navigate = useNavigate()
  const isPortal = me.kind === 'Portal'

  return (
    <MenuTrigger>
      <Button className="flex cursor-default items-center gap-2.5 rounded-full py-1 pr-2 pl-1 text-left transition-colors focus:outline-hidden hover:bg-subtle focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus data-[focus-visible]:outline-solid data-[focus-visible]:outline-2 data-[focus-visible]:outline-offset-2 data-[focus-visible]:outline-focus sm:rounded-md">
        <span
          aria-hidden="true"
          className={[
            'inline-flex size-8 shrink-0 items-center justify-center rounded-full font-display text-xs font-semibold',
            isPortal ? 'bg-info text-info-ink' : 'bg-accent text-accent-ink',
          ].join(' ')}
        >
          {initials(me.displayName)}
        </span>
        {/* Below sm the avatar stands alone; the name stays in the accessible name either way. */}
        <span className="sr-only flex-col leading-tight sm:not-sr-only sm:flex">
          <span className="text-sm font-medium text-ink">{me.displayName}</span>
          <span className="max-w-48 truncate text-xs text-muted">{me.email}</span>
        </span>
        <Icon name="chevronDown" className="hidden size-3.5 text-muted sm:block" />
      </Button>
      <Popover placement="bottom end" offset={6} className="min-w-56 overscroll-contain rounded-md border border-transparent bg-surface p-1 shadow-popover">
        <div className="border-b border-line px-3 pt-2 pb-2.5">
          <p className="text-xs text-muted">Signed in as</p>
          <p className="truncate text-sm font-medium text-ink">{me.email}</p>
        </div>
        <Menu
          aria-label="Account"
          className="pt-1 focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus"
          onAction={(key) => {
            if (key === 'sign-out') signOut.mutate(undefined, { onSuccess: () => navigate({ to: '/sign-in' }) })
          }}
        >
          <MenuItem
            id="sign-out"
            className="cursor-default rounded-sm px-3 py-1.5 text-sm focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-focus data-[focus-visible]:outline-solid data-[focus-visible]:outline-2 data-[focus-visible]:-outline-offset-2 data-[focus-visible]:outline-focus data-[focused]:bg-subtle"
          >
            Sign out
          </MenuItem>
        </Menu>
      </Popover>
    </MenuTrigger>
  )
}
