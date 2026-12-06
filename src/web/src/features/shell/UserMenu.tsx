import { useNavigate } from '@tanstack/react-router'
import { Button, Menu, MenuItem, MenuTrigger, Popover } from 'react-aria-components'
import { useMe, useSignOut } from '@/features/auth/session'

export function UserMenu() {
  const me = useMe()
  const signOut = useSignOut()
  const navigate = useNavigate()

  return (
    <MenuTrigger>
      <Button className="flex cursor-default flex-col items-end rounded-md px-2.5 py-1 text-right focus:outline-hidden hover:bg-subtle focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus data-[focus-visible]:outline-solid data-[focus-visible]:outline-2 data-[focus-visible]:outline-offset-2 data-[focus-visible]:outline-focus">
        <span className="text-sm font-medium text-ink">{me.displayName}</span>
        <span className="text-xs text-muted">{me.email}</span>
      </Button>
      <Popover placement="bottom end" className="min-w-44 overscroll-contain rounded-md border border-transparent bg-surface p-1 shadow-popover">
        <Menu
          className="focus:outline-hidden focus-visible:outline-solid focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus"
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
