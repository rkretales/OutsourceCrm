import { useNavigate } from '@tanstack/react-router'
import { Button, Menu, MenuItem, MenuTrigger, Popover } from 'react-aria-components'
import { useMe, useSignOut } from '@/features/auth/session'

export function UserMenu() {
  const me = useMe()
  const signOut = useSignOut()
  const navigate = useNavigate()

  return (
    <MenuTrigger>
      <Button className="flex cursor-default flex-col items-end rounded-md px-2 py-1 text-right hover:bg-subtle data-[focus-visible]:outline-2 data-[focus-visible]:outline-accent">
        <span className="text-sm font-medium">{me.displayName}</span>
        <span className="text-xs text-muted">{me.email}</span>
      </Button>
      <Popover placement="bottom end" className="min-w-44 rounded-md border border-line bg-surface p-1 shadow-sm">
        <Menu
          className="outline-none"
          onAction={(key) => {
            if (key === 'sign-out') signOut.mutate(undefined, { onSuccess: () => navigate({ to: '/sign-in' }) })
          }}
        >
          <MenuItem id="sign-out" className="cursor-default rounded px-3 py-1.5 text-sm outline-none data-[focused]:bg-subtle">
            Sign out
          </MenuItem>
        </Menu>
      </Popover>
    </MenuTrigger>
  )
}
